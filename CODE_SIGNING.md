# Code signing policy

十年输入法 / DecadeIME is an open-source Windows input-method project. The
project intends to distribute signed release artifacts built from the public
source in this repository.

## Signing provider

Free code signing provided by [SignPath.io](https://signpath.io/), certificate
by [SignPath Foundation](https://signpath.org/).

## Team roles

- Author and maintainer: [Schriefferrr](https://github.com/Schriefferrr)
- Reviewer and release approver: [Schriefferrr](https://github.com/Schriefferrr)
- Signing approver: [Schriefferrr](https://github.com/Schriefferrr)

All maintainers are expected to enable multi-factor authentication on GitHub
and SignPath. Pull requests from outside contributors require review before
merge. A release is eligible for signing only after the repository's tests and
the release verification script pass.

## What is signed

The signing scope is limited to binaries built from this repository:

- `十年输入法.exe` (the WPF settings center and maintenance UI);
- `安装十年输入法.exe` (the launcher built from `src/WinImeNext.Launcher`);
- `卸载十年输入法.exe` (the same launcher with the uninstall entry point);
- project-owned release artifacts derived from those binaries.

Upstream components retain their own provenance and licenses. The official
Weasel installer, Rime dictionaries, fonts, Python runtime, CTranslate2 and
SentencePiece binaries are third-party components and are not represented as
signed by this project. Their versions, hashes and licenses are recorded in
`WinImeNext/THIRD-PARTY-NOTICES.md` and `release-manifest.json`.

## Privacy

The input method runs locally. It does not upload typed text, clipboard
history, English gloss lookups or translation requests. The offline translator
uses local files only and does not call a network API. Clipboard history is
stored on the user's computer and can be exported or deleted by the user.

See [PRIVACY.md](PRIVACY.md) for the full statement.

## Release verification

Before signing, the release workflow must build from a reviewed commit and run
the tests. After signing, the release manager verifies the Authenticode status,
the RFC 3161 timestamp and the SHA-256 hashes published in the release notes.
The SignPath configuration and its GitHub Actions integration are maintained
in this repository; signing credentials are never committed to source control.
