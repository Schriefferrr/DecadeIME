# Privacy

十年输入法 / DecadeIME is designed as a local-first Windows input method.

- Typed Chinese text and candidate selections are processed locally by the
  installed Rime/Weasel engine.
- English gloss lookups use the bundled local dictionary. When the optional
  translator is installed, its model and queue files are local.
- Clipboard history is stored on the user's computer and is captured only while
  the settings center is running. The user can edit, delete, export or clear it.
- The project does not operate an account system, telemetry endpoint or cloud
  translation service.
- Network access is used only for user-requested downloads, such as checking
  for a release or downloading a package from GitHub.
- The installer and settings center write only the local files, registry keys
  and input-method registrations described in `WinImeNext/DEPLOYMENT.md`.

Third-party components have their own privacy and license terms; see
`WinImeNext/THIRD-PARTY-NOTICES.md`.
