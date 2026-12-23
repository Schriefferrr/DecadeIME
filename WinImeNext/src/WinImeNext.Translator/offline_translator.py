"""Offline Chinese-to-English helper for DecadeIME.

This module deliberately uses CTranslate2's native extension and
SentencePiece's SWIG module directly. The input method only needs CPU
inference; avoiding a NumPy import keeps the bundled runtime small.
"""

from __future__ import annotations

import ctypes
import importlib.util
import os
import re
import sys
import threading
import time
from pathlib import Path


MAX_SOURCE_CHARS = 80
MAX_OUTPUT_CHARS = 96
MAX_CACHE_ENTRIES = 20000
_CJK_RE = re.compile(r"[\u3400-\u9fff]")
_CONTROL_RE = re.compile(r"[\x00-\x1f\x7f]")
_SPACE_RE = re.compile(r"\s+")
_EDGE_PUNCTUATION = " \t\r\n.,!?;:，。！？；："


def normalize_source(text: str) -> str:
    text = _CONTROL_RE.sub("", text or "").strip()
    return _SPACE_RE.sub(" ", text)[:MAX_SOURCE_CHARS]


def normalize_gloss(text: str) -> str:
    """Return a concise input-method gloss, or an empty string if unusable."""
    value = _SPACE_RE.sub(" ", (text or "").replace("▁", " ")).strip()
    value = value.strip(_EDGE_PUNCTUATION)
    if not value or len(value) > MAX_OUTPUT_CHARS:
        return ""
    if _CJK_RE.search(value):
        return ""
    # A repeated-token loop is a model failure, not a translation.
    words = re.findall(r"[A-Za-z']+", value.lower())
    if len(words) >= 8:
        tail = words[-6:]
        if len(set(tail)) <= 2:
            return ""
    if value[0].isupper() and not value.startswith(("I ", "I'", "I,")):
        first_words = re.findall(r"[A-Za-z']+", value)
        proper_name = (
            len(first_words) >= 2
            and first_words[1][0].isupper()
            and first_words[0].lower() not in {"the", "a", "an"}
        )
        if not proper_name:
            value = value[0].lower() + value[1:]
    return value


def _load_ctranslate2(runtime_dir: Path):
    package_dir = runtime_dir / "Lib" / "site-packages" / "ctranslate2"
    os.add_dll_directory(str(package_dir))
    ctypes.CDLL(str(package_dir / "ctranslate2.dll"))
    # libiomp5md.dll must be loaded before the extension on Windows.
    iomp = package_dir / "libiomp5md.dll"
    if iomp.exists():
        ctypes.CDLL(str(iomp))

    import types

    package = types.ModuleType("ctranslate2")
    package.__path__ = [str(package_dir)]
    sys.modules["ctranslate2"] = package
    ext_path = next(package_dir.glob("_ext.cp*.pyd"))
    spec = importlib.util.spec_from_file_location("ctranslate2._ext", ext_path)
    if spec is None or spec.loader is None:
        raise ImportError(f"Cannot load CTranslate2 extension: {ext_path}")
    ext = importlib.util.module_from_spec(spec)
    sys.modules["ctranslate2._ext"] = ext
    spec.loader.exec_module(ext)
    return ext


def _load_sentencepiece(runtime_dir: Path):
    site = str(runtime_dir / "Lib" / "site-packages")
    if site not in sys.path:
        sys.path.insert(0, site)
    import sentencepiece as spm

    return spm


class OfflineTranslator:
    def __init__(
        self,
        runtime_dir: str | os.PathLike[str],
        model_dir: str | os.PathLike[str],
        *,
        threads: int = 4,
        beam_size: int = 4,
    ) -> None:
        self.runtime_dir = Path(runtime_dir)
        self.model_dir = Path(model_dir)
        self.threads = max(1, min(int(threads), 8))
        self.beam_size = max(1, min(int(beam_size), 6))
        self._ct2 = _load_ctranslate2(self.runtime_dir)
        self._spm = _load_sentencepiece(self.runtime_dir)
        self._translator = self._ct2.Translator(
            str(self.model_dir),
            device="cpu",
            compute_type="int8",
            inter_threads=1,
            intra_threads=self.threads,
        )
        self._source_sp = self._load_spm(self.model_dir / "source.spm")
        self._target_sp = self._load_spm(self.model_dir / "target.spm")
        self._lock = threading.Lock()

    def _load_spm(self, path: Path):
        processor = self._spm.SentencePieceProcessor()
        if not processor.load(str(path)):
            raise RuntimeError(f"Cannot load SentencePiece model: {path}")
        return processor

    def translate(self, source: str) -> str:
        source = normalize_source(source)
        if not source or not _CJK_RE.search(source):
            return ""
        with self._lock:
            tokens = self._source_sp.encode(source, out_type=str)
            # The source sentence-end token is required by the converted
            # Marian model. Its published Android config omits this flag.
            tokens = list(tokens) + ["</s>"]
            result = self._translator.translate_batch(
                [tokens],
                beam_size=self.beam_size,
                max_decoding_length=48,
            )[0]
            output = self._target_sp.decode(result.hypotheses[0])
        return normalize_gloss(output)


class LocalTranslationCache:
    """Small append-only TSV cache shared with the Rime Lua filter."""

    def __init__(self, cache_path: str | os.PathLike[str]) -> None:
        self.path = Path(cache_path)
        self.revision_path = self.path.with_suffix(".rev")
        self._revision = 0
        self._lock = threading.Lock()
        self._entries: dict[str, str] = {}
        self._load()

    def _load(self) -> None:
        try:
            with self.path.open("r", encoding="utf-8-sig", errors="replace") as stream:
                for line in stream:
                    key, sep, value = line.rstrip("\r\n").partition("\t")
                    if sep and key and value:
                        self._entries[key] = value
        except FileNotFoundError:
            pass
        try:
            self._revision = int(self.revision_path.read_text(encoding="ascii").strip())
        except (FileNotFoundError, ValueError):
            self._revision = 0

    def get(self, key: str) -> str:
        with self._lock:
            return self._entries.get(key, "")

    def set(self, key: str, value: str) -> None:
        self.set_many([(key, value)])

    def set_many(self, entries: list[tuple[str, str]]) -> None:
        changed = False
        with self._lock:
            for key, value in entries:
                key = normalize_source(key)
                value = normalize_gloss(value)
                if not key or not value or self._entries.get(key) == value:
                    continue
                self._entries[key] = value
                changed = True
            if not changed:
                return
            self._write_locked()

    def _write_locked(self) -> None:
        self.path.parent.mkdir(parents=True, exist_ok=True)
        temporary = self.path.with_suffix(self.path.suffix + ".tmp")
        if len(self._entries) > MAX_CACHE_ENTRIES:
            # Keep the newest half when a long-lived installation grows.
            keys = list(self._entries)
            for old in keys[: len(keys) // 2]:
                self._entries.pop(old, None)
        with temporary.open("w", encoding="utf-8", newline="\n") as stream:
            for item_key in sorted(self._entries):
                stream.write(f"{item_key}\t{self._entries[item_key]}\n")
        os.replace(temporary, self.path)
        self._revision += 1
        revision_tmp = self.revision_path.with_suffix(".tmp")
        revision_tmp.write_text(str(self._revision), encoding="ascii")
        os.replace(revision_tmp, self.revision_path)


def _parse_queue_lines(lines: list[str]) -> list[tuple[str, str]]:
    items: list[tuple[str, str]] = []
    for line in lines:
        key, sep, text = line.partition("\t")
        if sep and key and text:
            items.append((key.strip(), normalize_source(text)))
    return items


def _acquire_single_instance() -> int | None:
    kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
    kernel32.CreateMutexW.argtypes = [ctypes.c_void_p, ctypes.c_bool, ctypes.c_wchar_p]
    kernel32.CreateMutexW.restype = ctypes.c_void_p
    handle = kernel32.CreateMutexW(None, False, "Local\\DecadeIME.OfflineTranslator")
    if not handle:
        raise OSError(ctypes.get_last_error())
    if ctypes.get_last_error() == 183:  # ERROR_ALREADY_EXISTS
        kernel32.CloseHandle(handle)
        return None
    return handle


def run_worker(
    runtime_dir: Path,
    model_dir: Path,
    state_dir: Path,
    *,
    threads: int = 4,
    once: bool = False,
) -> int:
    mutex = _acquire_single_instance()
    if mutex is None and not once:
        return 0
    cache = LocalTranslationCache(state_dir / "decade-en-cache.tsv")
    queue_path = state_dir / "decade-en-queue.tsv"
    status_path = state_dir / "decade-en-worker.txt"
    translator: OfflineTranslator | None = None
    error = ""
    try:
        translator = OfflineTranslator(runtime_dir, model_dir, threads=threads)
    except Exception as exc:  # Keep the caller's input method alive.
        error = f"{type(exc).__name__}: {exc}"
        status_path.parent.mkdir(parents=True, exist_ok=True)
        status_path.write_text(f"error\t{error}\n", encoding="utf-8")
        return 2

    status_path.parent.mkdir(parents=True, exist_ok=True)
    status_path.write_text(
        f"ready\tpid={os.getpid()}\tthreads={translator.threads}\n",
        encoding="utf-8",
    )
    if cache._revision <= 0:
        cache._revision = 1
        cache.revision_path.write_text("1", encoding="ascii")
    queue_offset = 0
    partial = ""
    try:
        while True:
            try:
                size = queue_path.stat().st_size
            except FileNotFoundError:
                size = 0
            if size < queue_offset:
                queue_offset = 0
                partial = ""
            if size > queue_offset:
                with queue_path.open("rb") as stream:
                    stream.seek(queue_offset)
                    chunk = stream.read()
                    queue_offset = stream.tell()
                decoded = partial + chunk.decode("utf-8-sig", errors="replace")
                lines = decoded.splitlines()
                if decoded and not decoded.endswith(("\n", "\r")):
                    partial = lines.pop() if lines else decoded
                else:
                    partial = ""
                translations: list[tuple[str, str]] = []
                for key, text in _parse_queue_lines(lines):
                    if cache.get(key):
                        continue
                    translations.append((key, translator.translate(text)))
                cache.set_many(translations)
            if once:
                time.sleep(0.25)
                return 0
            time.sleep(0.08)
    except KeyboardInterrupt:
        return 0


if __name__ == "__main__":
    arguments = sys.argv[1:]
    values: dict[str, str] = {}
    once = "--once" in arguments
    index = 0
    while index < len(arguments):
        name = arguments[index]
        if name in {"--runtime-dir", "--model-dir", "--state-dir", "--threads"}:
            if index + 1 >= len(arguments):
                raise SystemExit(f"missing value for {name}")
            values[name] = arguments[index + 1]
            index += 2
        else:
            index += 1
    for required in ("--runtime-dir", "--model-dir", "--state-dir"):
        if required not in values:
            raise SystemExit(f"missing {required}")
    raise SystemExit(
        run_worker(
            Path(values["--runtime-dir"]),
            Path(values["--model-dir"]),
            Path(values["--state-dir"]),
            threads=int(values.get("--threads", "4")),
            once=once,
        )
    )
