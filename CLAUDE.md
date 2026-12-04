# CLAUDE.md

Rules and settled decisions for working on Animated Weather. [AGENTS.md](AGENTS.md) (from the plugin
template) holds the Macro Deck SDK rules and the Store gate; read it before changing code. Where the two
disagree on style or naming, this file wins. Where the current Macro Deck docs or Creator Guidelines
disagree with either, the docs win, and the change is noted in [DECISIONS.md](DECISIONS.md).

## Acronym key

| Acronym | Meaning |
| --- | --- |
| CLI | Command-line interface (`macrodeck-plugin`) |
| GIF | Graphics Interchange Format |
| HTTPS | HTTP over TLS |
| ID | Identifier |
| MIT | The MIT License |
| OIDC | OpenID Connect |
| SDK | Software development kit |
| TLS | Transport Layer Security |
| UI | User interface |
| WMO | World Meteorological Organization |
| WSL | Windows Subsystem for Linux |

## Goal

A Macro Deck 3.1 widget type that shows the current weather over a looping sky animation matched to the
condition, published through the Macro Deck Creator Portal so it installs from the Macro Deck Store.

Target tile, matching the built-in Weather widget as Brent uses it today:

- Scalable to any tile size and shape. Compact style: animated condition icon, temperature, condition text, 5-day forecast,
  no location label.
- Day and night variants.
- Location is a per-widget setting with no hardcoded default.

## Settled decisions (change only when Brent says so)

| Item | Value |
| --- | --- |
| Publisher | Shift84Labs |
| GitHub account | Shift84Labs (`gh` is logged in as it) |
| Package ID | `io.github.shift84labs.macrodeck-animated-weather` (the manifest pattern bans `_`). Permanent once the Creator Portal project exists: confirm with Brent before that step. |
| Repository | `Shift84Labs/macrodeck_animated_weather`, private until just before the Creator Portal connects it |
| License | MIT, for code and our art; Meteocons icons are MIT by Bas Milius |
| Art | Our own canvas sky scenes (`tools/sky_scenes/`) plus Meteocons icons (MIT, credited in THIRD_PARTY_NOTICES.md). Baked to animated WebP with Playwright. No other third-party images. |
| Release path | Testers first (Brent plus up to 10 invited accounts). Public review only after a week of daily use. An approved version cannot change, and a Package ID stays taken after unlisting. |
| Weather source | Open-Meteo only (forecast and geocoding APIs), location per widget, poll at most every 15 min. Credit "Weather data by Open-Meteo.com". |
| Dev setup | .NET SDK, CLI and repo in WSL (Ubuntu 24.04). Test Macro Deck on the Windows host. |

## Stages

Work one stage at a time and stop for Brent's go-ahead at each STOP. Show proof (command output or a
screenshot) before calling a stage done. Update [HANDOFF.md](HANDOFF.md) at every STOP.

1. Toolchain (done 2026-12-03).
2. Feasibility spike: animated GIF or WebP backdrop on a widget, on the stub host, the real host and the
   browser deck client; tile pixel size and backdrop scaling.
3. Weather data: Macro Deck's weather variables versus Open-Meteo. Poll at most every 15 minutes, cache the
   last good result, map every WMO code.
4. Animations: generator script, day and night per condition, seamless 4 to 8 second loops, each under the
   2 MiB UI resource limit, a darkened band behind text, a static frame for reduced motion. Contact sheet
   and samples first.
5. The widget: full layout and settings, analyzers clean, tests, `macrodeck-plugin test`, edge cases.
6. Publish: STOP before each outward step.

## Working rules

- Never run installers without Brent's say-so; he approves them per case.
- Do not push, change repository visibility or create releases without Brent's go-ahead.
- The repository will be public: no secrets, tokens, internal hostnames, IP addresses, or anything about
  Brent's employer or work network, in any file or commit. `.macrodeck-dev-state/` holds the pairing
  credential and stays ignored.
- Network: the only outbound traffic is the weather source over HTTPS. No telemetry. No listeners beyond
  what the SDK opens on 127.0.0.1.
- Small commits with clear messages.

## Writing and naming

- Never use em dashes in anything: docs, comments, commit messages, UI text. Use a comma, colon, period or
  plain hyphen.
- Every `.md` file that uses acronyms carries an "Acronym key" table near the top.
- Use `_` in file and variable names unless a tool or convention requires otherwise. C# types and
  namespaces follow .NET PascalCase; Macro Deck ids (plugin id, local ids) must be kebab-case.
- Answers to Brent: result first, 3 to 6 sentences unless asked for more. Say "I don't know" rather than
  guess. Time estimates in real units.

## Repo docs

| File | Purpose |
| --- | --- |
| [HANDOFF.md](HANDOFF.md) | Current status and next step, updated at every STOP |
| [DECISIONS.md](DECISIONS.md) | Dated, one line per decision |
| [README.md](README.md) | What the plugin is and how to build it |
| [CHANGELOG.md](CHANGELOG.md) | User-facing changes per release |
| [AGENTS.md](AGENTS.md) | Macro Deck SDK rules and the Store gate, from the template |
| [docs/template_guide.md](docs/template_guide.md) | The plugin template's original README |
