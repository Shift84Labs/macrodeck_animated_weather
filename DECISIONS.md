# Decisions

Dated, one line per decision. Newest at the bottom.

## Acronym key

| Acronym | Meaning |
| --- | --- |
| CLI | Command-line interface (`macrodeck-plugin`) |
| GIF | Graphics Interchange Format |
| WebP | Google's WebP image format |
| ID | Identifier |
| MIT | The MIT License |
| SDK | Software development kit |
| WSL | Windows Subsystem for Linux |

## Log

- 2026-12-03: Publisher and GitHub account are Shift84Labs; repository `Shift84Labs/macrodeck_animated_weather`, private until the Creator Portal step.
- 2026-12-03: Package ID `io.github.shift84labs.macrodeck-animated-weather`. The manifest id pattern forbids underscores, so the hyphen form is required. Reconfirm before the Creator Portal project is created.
- 2026-12-03: License MIT for code and art; art drawn procedurally by a script in this repo.
- 2026-12-03: Dev toolchain in WSL (Ubuntu 24.04): .NET SDK 10.0.115 from `ppa:dotnet/backports`, `MacroDeck.Plugin.Cli` 3.1.0. Test Macro Deck 3.1.0 on the Windows host.
- 2026-12-03: Pin `MacroDeckSdkVersion` to 3.1.0. The template's `3.0.0-*` float resolved to 3.0.0, not the newest release.
- 2026-12-03: Platforms `win-x64` and `linux-x64` only, the two that can be tested on this machine. `osx-arm64` left out until someone can test it.
- 2026-12-03: Template README moved to `docs/template_guide.md`; `README.md` now describes this plugin.
- 2026-12-03: Spike art format WebP, not GIF: about 5x smaller and no palette banding. Pending the phone check.
- 2026-12-03: Commits carry no AI co-author trailer, per the template's AGENTS.md. Pending Brent's confirmation.
- 2026-12-03: Widget is scalable to any tile size and shape (replaces the fixed 3x4 target from the first prompt).
- 2026-12-03: Design direction (prototype, pending final go-ahead): full-bleed animated sky scene per condition, written as our own canvas code in `tools/sky_scenes/`, with an animated Meteocons (MIT) condition icon on top.
- 2026-12-03: Background motion at 0.5x of the first prototype, so one seamless loop is 12 s. Rain streaks stay at 1.0x; clouds in rain and storm scenes run at 0.5x like the rest.
