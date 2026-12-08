# Handoff

## Acronym key

| Acronym | Meaning |
| --- | --- |
| CLI | Command-line interface (`macrodeck-plugin`) |
| CSS | Cascading Style Sheets |
| DOM | Document Object Model |
| GIF | Graphics Interchange Format |
| HTTP | Hypertext Transfer Protocol |
| HTTPS | HTTP over TLS |
| px | CSS pixels |
| SDK | Software development kit |
| TLS | Transport Layer Security |
| UI | User interface |
| MiB | Mebibyte (1,048,576 bytes) |
| AI | Artificial intelligence |
| SPDX | Software Package Data Exchange (license identifiers) |
| WMO | World Meteorological Organization |
| WSL | Windows Subsystem for Linux |

## Status (2026-12-08): Stage 6, portal project connected; GitHub release v1.0.0 next (STOP)

Creator Portal project created (Draft, Plugin / Integration). Listing saved but not submitted: Summary,
categories Information & Data and Utilities, tags weather, forecast, widget, animated, open-meteo, AI "Made
with AI: only ships AI-created assets". README badge matches the portal's code. Repository connected under
Builds; no builds yet. Tester builds stay installable for 30 days. Still needed before Submit for Review: at
least one screenshot (1920 x 1080 recommended), the tester week.


`main` is pushed to `Shift84Labs/macrodeck_animated_weather`, now public, default branch `main`, the only
branch on the remote (`feature/stage5_widget` stays local). Before going public, the full history was scanned
again: one author (the Shift84Labs noreply address), no co-author trailers, no location, name, email,
tokens or IP addresses, and `.macrodeck-dev-state/` never committed. No workflow ran: `release.yml` only fires on a published
release. Pushing a workflow file needs the `workflow` scope on the `gh` token; it is added now.


Stage 5 approved by Brent. Stage 6 choices (DECISIONS.md, 2026-12-08): Package ID reconfirmed, AI declaration
`generatedAssets: true`, new icon (`docs/stage6_icon_preview.png`), release through Macro Deck's official
workflow with one build per platform, art shipped once (package 43.8 MB instead of 85 MB).

Done locally before the push:

- `.github/workflows/release.yml`, manifest `ai` block, icon, README Store badge and releasing note.
- Packed artifact validates at Publication level with 0 errors and 0 warnings; the packed layout ran against
  the real host and every image loaded from the package-root `Art/` folder.

Publish flow (docs.macro-deck.app, creator-portal pages):

1. Create the GitHub repository and push (STOP). Done 2026-12-08.
2. Make it public (STOP); the Creator Portal only offers public repositories. Done 2026-12-08.
3. Brent creates the Creator Portal project at https://creators.macro-deck.app (sign-in redirects to
   auth.macro-deck.app; the docs overview page has no link to it), type Plugin / Integration, Package ID as above, and connects the
   repository through the Macro Deck Platform App. Done 2026-12-08.
4. Publish GitHub release `v1.0.0` (STOP); the workflow builds, tests and uploads the build.
5. Brent: Create release in the portal (needs a hand-test tick: the phone or web client check happens here),
   invite testers (up to 10), a week of daily use, then Submit for Review (STOP).

CLI notes: `run --artifact` fails on Ubuntu (resolves `ubuntu.24.04-x64`, no fallback to `linux-x64`); launch the
extracted DLL by absolute path instead. `run --executable` reads `manifest.json` beside the DLL, unlike the host.

## Status (2026-12-07): Stage 5 STOP

Stage 5 is ready for Brent's review. Branch `feature/stage5_widget`, local, not pushed, working tree clean.

| Check | Result |
| --- | --- |
| Release build | 0 warnings, 0 errors (analyzers on) |
| `dotnet test` | 36 passed |
| `macrodeck-plugin test` | 27 passed, 0 failed, 23 skipped (capabilities the plugin does not declare) |
| Real host | Search, save, every setting, Animate off and on, all layouts, night art, age line (below) |
| Web client and phone | Not tested: skipped by Brent at this STOP |

Store gate, checked 2026-12-07 against Creator Guidelines version 7 (all 14 sections read):

| # | Rule | Result |
| --- | --- | --- |
| 1 | Creator Guidelines | Holds for the code. Fixed during the review: a failed place search showed the raw exception text (section 6); now a plain message. Stage 6 items below. |
| 2 | No blocked package | Holds: the blocked list is empty. |
| 3 | SDK at least the minimum | Holds: 3.1.0, minimum 3.0.0. |
| 4 | Only allowed Macro Deck packages | Holds: all 10 `MacroDeck.*` packages in the graph are on the allowed list. |
| 5 | Manifest author, license, repository | Holds: publisher `Shift84Labs`, `MIT`, `https://github.com/Shift84Labs/macrodeck_animated_weather`. |
| 6 | Conformance suite | Holds locally on linux-x64; the publishing workflow runs it per platform. |

Guidelines items for Stage 6, each needing Brent:

- Public repository (section 1), and the README badge from the Creator Portal (sections 1 and 10).
- AI declaration in the manifest and the Creator Portal (section 9): code, docs and the scene art (drawn by
  AI-assisted code) were made with AI help. An inaccurate declaration counts as misleading. The manifest
  schema URL did not return JSON, so the manifest field name is still to confirm.
- Package icon (section 10): `Assets/icon.svg` is still the plain sun-and-cloud from the scaffold. It fits the
  theme but was not designed for this plugin; consider one drawn from our own art.
- Screenshots of real tiles and a store description with requirements (internet, Open-Meteo) and limits
  (section 10).
- Section 6 asks the publisher to test in a representative environment: the phone or web client check is
  still owed before publishing.

## Status (2026-12-07): Stage 5 real-host test mostly done

Branch `feature/stage5_widget`, local, not pushed. Working tree clean. `dotnet build`: 0 warnings, 0 errors.
`dotnet test`: 34 passed.

Verified on the real host (Macro Deck 3.1.0, settings editor driven through the admin page in Chrome):

- Place search: typing a city shows the matches as cards; picking one clears "Location is required"; Save works
  and the tile shows live weather. The saved place reloads as the selected card.
- Units, Forecast days and Animate background now save. Animate off swaps the scene and current icon to the
  still frames; on brings the animation back.
- Every layout, using Developer Tools, UI Previews at 150x150, 300x150, 150x300, 300x300, 450x300 and 600x300 for
  all 6 scenarios (Five days, No forecast, Thunderstorm night, Longest text, Two hours old, No location): no
  clipped text. Night art and the "2 h ago" age line render.
- Forecast strip corners match the tile.

Bugs found and fixed today, each with a test (details in DECISIONS.md):

- Location, then Units, Forecast days and Animate were unbound, so their values never reached the saved data.
- ArtLibrary deadlock: an art upload finishing mid-render froze the plugin; every tile and editor timed out.
- Text clipped with an ellipsis on 1x1, portrait and one-row wide tiles.

Still open:

- Web deck client and phone: the client asks for a pairing code, which only Brent enters.
- `tools/sky_scenes/preview.html` still uses the old scene names.
- Then the Stage 5 STOP review.

## Status (2026-12-04): Stage 5 checkpoint, real-host test next

Branch `feature/stage5_widget` (local, not pushed). Stage 4 art is approved and committed on `main`.

Done:

- Widget code: `src/AnimatedWeather/Weather/` (Open-Meteo client, WMO map, shared 15 minute feeds with storage
  cache and backoff), `Art/ArtLibrary.cs` (register on demand, release 60 s after last use), `Widget/` (settings,
  responsive view, config view with city search, per-tile session, previews). Spike code and the template's
  example action are removed.
- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: 27 passed.
- `macrodeck-plugin test`: exit 0, 27 passed, 0 failed, 23 skipped (capabilities the plugin does not declare).
- `macrodeck-plugin preview render` at 1x1, 2x1, 2x2, 4x1, 4x2, 1x2 and 3x3: every layout builds. The CLI often
  captures before the larger art finishes uploading, so scenes and icons can be missing in its PNGs.

Not verified yet (needs the real host and Brent): the settings view and city search in Macro Deck, art in real
tiles, all layouts on the deck, the phone browser, and day/night and outage behavior over time.

## Status (2026-12-04): Stage 4 STOP

Stage 3 done: Open-Meteo only, location per widget (`docs/weather_data.md`).

Stage 4 (animations) samples ready for Brent's review:

- Contact sheet, one still per scene with its icon: `docs/stage4_contact_sheet.png` (20 scenes: clear, mainly
  clear, partly cloudy, overcast, fog, drizzle, rain, snow, thunderstorm, plain fallback; day and night).
- Animated samples, final baked WebP: `docs/stage4_samples/` (mainly clear day 0.34 MiB, rain night 1.71 MiB,
  storm day 1.71 MiB). Review page screenshot: `docs/stage4_samples/review_page.jpg`.
- Scenes: `tools/sky_scenes/scenes.js` (soft parallax clouds, dithered skies, text scrim). Contact sheet:
  `tools/sky_scenes/contact_sheet.py`. Bakers: `bake_scenes.py`, `tools/meteocons/bake_icons.py` (29 mapped icons
  vendored, animated and static).
- Delivery: art embedded, registered on demand (see DECISIONS.md).
- Cloud rework after Brent's first review ("clouds on clear days could look better"): fair-weather scenes now
  use lit cumulus sprites. New mainly clear day sample 0.34 MiB; clear day 0.24, partly cloudy day 0.59, partly
  cloudy night 0.66 MiB at 768x768, 15 fps.

Stage 4 decisions (2026-12-04): square plus wide scenes, per-widget "Animate background" setting, white N/A
icon, no AI trailer. Full art set baked and committed: `src/AnimatedWeather/Art/scenes/` (80 files) and
`src/AnimatedWeather/Art/icons/` (58 files), 40.7 MiB, every file under 2 MiB. Rebuild with
`tools/sky_scenes/bake_scenes.py` and `tools/meteocons/bake_icons.py` (per-scene fps and quality in DECISIONS.md).

Stage 4 is done pending Brent's go-ahead for Stage 5.

## Stage 2 (done)

Stage 1 (toolchain) done. Stage 2 (feasibility spike) done except the phone check. Evidence is in
`docs/stage2_evidence/`.

| Check | Result |
| --- | --- |
| Stub host | `macrodeck-plugin run --stub-host`: session established (protocol v3), GIF and WebP registered as UI resources, widget type registered. |
| Preview | `macrodeck-plugin preview render --cells 3x4 --cells 1x1` with `--browser` pointing at Windows Chrome: backdrop drawn (`preview_render_webp_gif_1x1.png`). |
| Real host | Paired with Macro Deck 3.1.0 on Windows from WSL; type registered as `io.github.shift84labs.macrodeck-animated-weather::sky-spike`. Restart reconnects on the stored credential, no new prompt. |
| Browser deck client (desktop Chrome) | Animation plays: clouds move between screenshots 3 s apart (`browser_client_t0.png`, `browser_client_t3s.png`). The client draws the resource as a plain `<img>` with `object-fit`, so the browser's own decoder runs the animation. |
| Phone | Not tested yet (Brent unavailable). Open item: confirm the backdrop animates in the phone browser before relying on it. |
| Tile size | The test tile is 4 columns x 3 rows. Reference space 516 x 384 (120 per cell, 12 gap); on a 1920 x 855 viewport at device pixel ratio 1 it drew at 1081 x 805 CSS px (cells 251 px, gaps about 26 px). |
| Scaling | `cover` crops, `contain` letterboxes onto the tile background, `Zoom` is `scale()` about the centre, `OffsetX/Y` are fractions of the reference box (0.25 x 516 = 129 px) and expose bare background; nothing wraps (`framing_*.png`). |
| TLS | Port 8193 is plain HTTP, 8194 HTTPS with Macro Deck's own authority (not trusted in WSL). The plugin talks to the loopback-only plugin port from Macro Deck's port file (61004 this run), so no certificate is involved. |

## Design direction (set 2026-12-03, after the spike)

- Scalable widget: any tile size and shape.
- Layered tile: a full-bleed animated sky scene (our canvas code in `tools/sky_scenes/`), an animated Meteocons
  condition icon (MIT, vendored in `tools/meteocons/`), then text. Previewed live with `tools/sky_scenes/preview.html`.
- Speeds: background at 0.5x of the first prototype (12 s seamless loop); rain streaks at 1.0x.
- Baking: Playwright + headless Chromium in `.venv` steps each scene or SVG frame by frame into animated WebP
  (`tools/sky_scenes/bake_scenes.py`, `tools/meteocons/bake_icons.py`).
- Proven on the real deck: baked rain and storm scenes with their icons (`docs/research/deck_baked_*.png`).

## Findings that shape Stage 4

- WebP over GIF: about 5x smaller, no palette banding.
- Sample sizes at 768x768: rain 20 fps 1.56 MiB, storm 15 fps q60 1.77 MiB, partly cloudy 0.68 MiB. Icons at
  384 px: 286 to 498 KiB. All under the 2 MiB per-resource limit.
- Memory quota: Macro Deck holds registered resources in memory, 48 MiB per plugin. A full set (about 9
  conditions x day/night x 3 shapes) is about 65 MiB, so either register only what is on screen, or ship the
  art as a bundled icon pack (served from Macro Deck's icon store, no quota). Decide in Stage 4.
- Quality: a 768 px scene on a 4x3 tile is upscaled about 1.4x and dark gradients show compression blocks.
- Bake time: about 3.5 min per icon and 3 to 5 min per scene. Worth speeding up before baking the full set.
- Registered resources are dropped on a Macro Deck restart; the plugin re-registers in `InitializeAsync`.

## Notes for the next session

- `run` cannot discover the Windows host from WSL (it reads the port file in Linux `/tmp`). Read `%TEMP%\macro-deck-host.port` on Windows and pass `--host-url http://127.0.0.1:<port>`.
- Pass an absolute `--state-directory`: a relative one resolves against the build output, where `dotnet clean` would delete the credential.
- `AW_SPIKE_CYCLE=1` makes the spike tile cycle through the rain, partly cloudy and storm samples, 12 s each.
- Developer Mode can be turned off between test sessions.
- The settings editor is Macro Deck's admin web app at `http://127.0.0.1:<port>/admin` (the port from
  `%TEMP%\macro-deck-host.port`). Brent signs in; after that it can be driven in Chrome, including the
  Developer Tools, UI Previews tab.
- In UI Previews, change scenario and size by clicking the buttons. Changing the URL hash does not re-render
  the preview, so a script that only edits the hash measures a stale tile.
- To find clipped text, compare each single-line text's measured width (canvas `measureText` with its computed
  font) with its box width. `scrollWidth` misses text that ends in an ellipsis.
- Restart the plugin with the task tools or by PID. `pkill -f "<pattern>"` also matches the shell running it
  and kills that shell.
- Host log: `%APPDATA%\MacroDeck\logs\host-YYYYMMDD.log`. Session open or flush timeouts there mean the plugin
  is stuck, not the host.

## Next step

Brent reviews Stage 5 (status above). On his go-ahead, Stage 6 (publish), with a STOP before each outward
step: merge to `main`, push, make the repository public, Creator Portal project (reconfirm the Package ID
first), icon, screenshots, AI declaration, README badge. The phone or web client check is still owed before
release. The test widget is 4x3 because Brent resized it. Stage 6 (publish) follows, with a STOP before each outward step.
