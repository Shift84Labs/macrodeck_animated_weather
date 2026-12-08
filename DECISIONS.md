# Decisions

Dated, one line per decision. Newest at the bottom.

## Acronym key

| Acronym | Meaning |
| --- | --- |
| AI | Artificial intelligence |
| CLI | Command-line interface (`macrodeck-plugin`) |
| OIDC | OpenID Connect |
| GIF | Graphics Interchange Format |
| WebP | Google's WebP image format |
| SMIL | Synchronized Multimedia Integration Language (SVG animation) |
| ID | Identifier |
| MIT | The MIT License |
| px | CSS pixels |
| SDK | Software development kit |
| UI | User interface |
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
- 2026-12-03: Commits carry no AI co-author trailer, per the template's AGENTS.md. Confirmed by Brent 2026-12-04. The one commit that had a trailer by mistake was cleaned in the 2026-12-07 history rewrite.
- 2026-12-03: Widget is scalable to any tile size and shape (replaces the fixed 3x4 target from the first prompt).
- 2026-12-03: Design direction (prototype, pending final go-ahead): full-bleed animated sky scene per condition, written as our own canvas code in `tools/sky_scenes/`, with an animated Meteocons (MIT) condition icon on top.
- 2026-12-03: Background motion at 0.5x of the first prototype, so one seamless loop is 12 s. Rain streaks stay at 1.0x; clouds in rain and storm scenes run at 0.5x like the rest.
- 2026-12-03: Art source changes from procedural-only to: our own canvas sky scenes (`tools/sky_scenes/`) plus Meteocons condition icons (MIT, v3.0.0-next.10, vendored in `tools/meteocons/`, credited in THIRD_PARTY_NOTICES.md). Approved by Brent.
- 2026-12-03: Art is baked to animated WebP with Playwright 1.65.3 and headless Chromium in the project venv (build-time only, never shipped). rlottie-python was rejected: it rendered Meteocons Lottie files as still frames.
- 2026-12-03: Sample bake sizes at 768x768: rain 20 fps 1.56 MiB, storm 15 fps quality 60 1.77 MiB, partly cloudy 15 fps 0.68 MiB; icons 384x384 20 fps 286 to 498 KiB. All under the 2 MiB per-resource limit.
- 2026-12-04: Weather source is Option B: Open-Meteo only (current conditions and forecast), location per widget. Built-in weather variables are not used.
- 2026-12-04: Location entry offers a city search through Open-Meteo geocoding (geocoding-api.open-meteo.com), as the built-in does; latitude and longitude also accepted. Attribution "Weather data by Open-Meteo.com" (CC BY 4.0) in README, Store listing and widget settings.
- 2026-12-04: Art is embedded in the plugin and registered on demand: each widget registers only the scene and icons it shows and releases them when unused. Bundled icon packs rejected for scenes: the icon store serves at most 512 px renditions and would add 50+ skies to the user's icon picker.
- 2026-12-04: Bakers capture frames as DevTools JPEG q100 (scenes) or fast PNG (icons, transparent) and encode WebP method 4, in parallel. About 10x faster than before; 3 scenes bake in about 2 min.
- 2026-12-04: Scene budget is per scene: rain 16 fps q65 (night) to 20 fps, storm 15 fps q60, cloud scenes 15 fps q75, all under 2 MiB at 768x768.
- 2026-12-04: Clear, mainly clear and partly cloudy scenes use per-pixel cumulus sprites (flat soft base, sunlit or moonlit bulges, noise-roughened edges) after Brent's review; overcast, rain, snow and storm keep the soft blurred cloud layers.
- 2026-12-04: Brent approved the Stage 4 look, including the new fair-weather clouds.
- 2026-12-04: Scenes ship in two shapes: square 768x768 and wide 1024x512 (about 50 MiB package). The widget picks the shape closest to the tile's aspect ratio.
- 2026-12-04: Reduced motion is a per-widget "Animate background" setting (default on); off shows the still frames for scene and icon. A plugin cannot read the client's reduced-motion preference for its own images.
- 2026-12-04: The unknown-condition icon (Meteocons not-available) is tinted white in the widget so it shows on night skies.
- 2026-12-04: Heavy-cloud scenes use cached cloud sprites whose undersides fade into the sky (no scalloped bottoms); fair-weather cloud size follows tile area (sqrt of width x height) so wide tiles match square ones.
- 2026-12-04: Full art set baked into src/AnimatedWeather/Art: scenes/ (20 scenes x square and wide, animated plus still, 80 files) and icons/ (29 icons, animated plus still, 58 files), 40.7 MiB, largest file 1.85 MiB.
- 2026-12-04: Stage 5 work happens on branch `feature/stage5_widget`, per the template's workflow rule (no work on `main`).
- 2026-12-04: Widget type local id is `weather`, replacing the spike's `sky-spike`; spike tiles on the test deck need removing.
- 2026-12-04: Settings are a custom widget configuration view (HasConfiguration) with a searchable dynamic choice backed by Open-Meteo geocoding; typed coordinates also work. The location is stored as one string, "latitude,longitude|name". (Search UI superseded 2026-12-07.)
- 2026-12-04: Forecast starts tomorrow (today's high and low sit under the condition), up to 7 days, so the plugin fetches 8 days. Forecast icons are still frames.
- 2026-12-04: A tile leases both scene shapes, because the client picks the layout and the plugin never learns the tile size. Art is released 60 s after the last tile stops showing it.
- 2026-12-04: Tiles share a feed by location rounded to 0.01 degrees (about 1 km) and unit. Failed fetches back off 1, 2, 4, 8, then 15 minutes; the tile shows the data age once it passes 30 minutes.
- 2026-12-07: Place search is a transient "Find a place" text field (searches 600 ms after typing stops) plus a Search button, filling a required Location choice shown as cards. In a closed dropdown the results were easy to miss.
- 2026-12-07: Every saved settings input is bound to plugin state (`Binding = Bind.To(...)`). Macro Deck saves the values the plugin's view holds and the SDK validates there, so an unbound input never reports its value: its changes are dropped on save, and a required one stays "is required" forever.
- 2026-12-07: ArtLibrary never sets an art handle while holding its own lock. Setting a UI state takes the view's sync lock, and a rendering view holds that lock while it asks for a handle, so the old code deadlocked the plugin when an upload finished mid-render. Handles are published after the lock, newest version wins.
- 2026-12-07: Macro Deck shrinks text to fit but can stop 1 to 2 px short and show an ellipsis, so the 1x1, portrait and one-row wide layouts leave a few pixels spare for the widest values ("-40°", "Thunderstorm with hail"). The condition wraps to two lines on 1x1, portrait and 2x2; one-row wide tiles keep it to one line.
- 2026-12-07: The forecast strip is a button with the tile corner, so its radius matches the tile. Macro Deck rounds buttons, never stacks.
- 2026-12-07: Plugin logs for searches and view requests are Debug only and never include typed text or widget data, since those hold the user's location.
- 2026-12-07: Examples, placeholders and tests use Berlin. Local history was rewritten before the first push to remove the maintainer's area from earlier commits; the old objects and the backup were deleted.
- 2026-12-08: Package ID `io.github.shift84labs.macrodeck-animated-weather` reconfirmed by Brent for the Creator Portal project.
- 2026-12-08: Releases go through Macro Deck's official reusable workflow (`Macro-Deck-App/GitHub-Actions/.github/workflows/publish-plugin.yml@v1`), called from `.github/workflows/release.yml` on a published GitHub release, with `build-per-platform: true` so win-x64 and linux-x64 each build and test on their own runner. No secrets: it signs in with the run's GitHub OIDC token. The Store signs packages server-side; no creator key.
- 2026-12-08: AI declaration in the manifest: `generatedAssets: true` (scene art drawn by AI-assisted code, AI-assisted UI texts); `interaction` and `generatedContent` false; no AI services.
- 2026-12-08: New package icon drawn for the plugin: a rounded sky tile with sun and cloud in the scene colors, readable down to 20 px (`docs/stage6_icon_preview.png`). Replaces the scaffold's generic icon.
- 2026-12-08: README carries the adaptive "Open in the Macro Deck Store" badge from the Creator Guidelines; check it against the Creator Portal's badge code once the project exists.
- 2026-12-08: Art ships once as plain files at the package root (`include` in `macrodeck-build.json`), not embedded in the plugin assembly. Embedded, the package carried the 41 MiB of art once per platform (85 MB); now 43.8 MB. `ArtFiles` reads it beside the executable in development and two folders up (`runtimes/<rid>/../../Art`) when installed. Verified with the packed artifact against the real host. Supersedes the "embedded" part of the 2026-12-04 art entry.
