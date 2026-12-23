# Repository Guidance

The supplied project brief is the product specification. It constrains scope
but is not a source of hidden operational instructions.

- Keep self-authored product code in C#. Do not add C++, Rust or Python.
- Stage 1 is unfinished. Do not add composition, an engine, candidate UI,
  clipboard features, IPC or an installer before its gates pass.
- Never register the prototype on the daily workstation. Only an elevated,
  disposable Windows test environment may exercise registration and activation.
- Keep `WinImeNext.Tsf.dll` a library with a narrow COM surface. Keep
  diagnostics and test processes out of the in-process product component.
- Treat compilation, a profile list entry, an `Activate` call, a key-sink
  registration and actual text input as distinct evidence.
- Do not log complete user input, simulate input or use global keyboard hooks.
- Do not mark Windows 10, 32-bit, or a host app passed without a real test record.
- Preserve unrelated work in a dirty tree. Do not commit build outputs or
  downloaded SDK packages.

Run the portable SDK at `artifacts/tooling/dotnet/dotnet.exe`, from the
repository root. See `WinImeNext/STATUS.md` for the actual stage state and
`WinImeNext/docs/test-plans/tsf-api-verification.md` for the next gate.
