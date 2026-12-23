# Design Rules

## Settings Information Hierarchy

- **Keep the settings center first screen focused on the three highest-value
  controls: live preview, theme cards, and a small set of common parameters.**
  Move low-frequency parameters into an `Expander` with a visible disclosure
  arrow, and keep every existing value editable.
  Why: the settings center should feel calm and scannable; a dense grid of
  inputs makes users hunt for the controls they actually change.
  <!-- 2026-12-20: user asked to reduce the number of boxes and make the UI cleaner and more designed. -->

- **Keep appearance changes immediate and automatic. Use one contextual
  primary action for a destructive or explicit edit flow, not a global Save
  button.**
  Why: candidate appearance is tuned continuously against a live preview;
  requiring a separate save step makes the preview feel disconnected. Deletion
  and clearing are destructive and keep confirmation feedback.
  <!-- 2026-12-20: user asked for buttons that are logically placed and aligned with interaction and visual rules. -->

- **Keep navigation limited to ordinary-user product areas: 外观, 候选布局,
  剪切板. Do not add a separate Rime-file page or expose developer-only
  controls in the main settings center.**
  Why: file operations belong to installation/deployment tooling, while the
  settings center should stay practical and scannable.

- **For clipboard history, make pinning, search, page navigation, editing and
  export available without a separate panel. Keep the item list virtualized
  and use stable IDs for row actions.**
  Why: history can grow without a configured limit; row actions must remain
  correct after pinning or sorting changes the visible order.

- **Use a visible color swatch beside every editable color code, and open the
  palette from that swatch. Keep hexadecimal input for precision and alpha.**
  Why: color is faster to recognize and choose visually, while exact codes and
  translucent shadow colors still need a precise escape hatch.
  <!-- 2026-12-20: user asked for a palette instead of code-only color fields. -->

- **Use one consistent brand mark for the desktop entry, title bar, and window
  chrome. Keep the sidebar identity text singular and subordinate to the page
  title.**
  Why: repeated brand names compete with navigation and make the hierarchy feel
  mechanical; one mark plus one clear “设置中心” label is easier to scan.
  <!-- 2026-12-20: user asked to replace the icon and simplify the sidebar brand block. -->
