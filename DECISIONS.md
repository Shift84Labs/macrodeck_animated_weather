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
