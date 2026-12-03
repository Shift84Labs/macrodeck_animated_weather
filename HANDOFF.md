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
| WSL | Windows Subsystem for Linux |

## Status (2026-12-03): Stage 2 STOP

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

## Findings that shape Stage 4

- WebP over GIF: at 768 x 1032, 48 frames, WebP is 196 KB vs GIF 1.09 MB, and GIF shows palette halos around soft clouds.
- Art must match the tile aspect. A portrait image on a landscape tile under `cover` is upscaled about 2x and loses most of its height.
- Registered resources are held in memory and dropped on a Macro Deck restart; the plugin re-registers in `InitializeAsync`, which runs on every new session.

## Notes for the next session

- `run` cannot discover the Windows host from WSL (it reads the port file in Linux `/tmp`). Read `%TEMP%\macro-deck-host.port` on Windows and pass `--host-url http://127.0.0.1:<port>`.
- Pass an absolute `--state-directory`: a relative one resolves against the build output, where `dotnet clean` would delete the credential.
- `AW_SPIKE_CYCLE=1` makes the spike tile cycle through four framings every 6 s.
- Developer Mode can be turned off between test sessions.

## Next step

Brent: answer the open questions at the Stage 2 STOP, then go-ahead for Stage 3 (weather data).
