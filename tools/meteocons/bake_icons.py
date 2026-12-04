"""Bake vendored Meteocons SVG icons (SMIL animation) into seamless animated WebP with transparency.

Macro Deck draws SVG resources as a still PNG, so the animation is stepped here in headless Chromium:
pauseAnimations() then setCurrentTime(t) per frame, captured as a fast PNG on a transparent background. Every
vendored icon's SMIL durations divide 6 s, so one 6 s loop is seamless. Icons bake in parallel.

Usage:
    .venv/bin/python -I tools/meteocons/bake_icons.py <out_dir> [--size 384] [--fps 20] [--jobs 6] [name ...]
"""

import argparse
import base64
import io
import time
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

from PIL import Image
from playwright.sync_api import sync_playwright

LOOP_SECONDS = 6.0
SOURCE = Path(__file__).with_name("fill")
STATIC_SOURCE = Path(__file__).with_name("fill_static")


def capture(page, cdp, svg_text, size, times):
    page.set_content("<style>html,body{margin:0;background:transparent}svg{display:block}</style>" + svg_text)
    page.evaluate(f"() => {{ const s = document.querySelector('svg'); s.setAttribute('width', {size});"
                  f" s.setAttribute('height', {size}); s.pauseAnimations(); }}")
    frames = []
    for t in times:
        page.evaluate(f"() => document.querySelector('svg').setCurrentTime({t})")
        # Chromium now and then answers "Unable to capture screenshot" when no frame is ready yet; retry.
        for attempt in range(5):
            try:
                shot = cdp.send("Page.captureScreenshot", {"format": "png", "optimizeForSpeed": True,
                                "clip": {"x": 0, "y": 0, "width": size, "height": size, "scale": 1}})
                break
            except Exception:
                if attempt == 4:
                    raise
                page.wait_for_timeout(200)
        frames.append(Image.open(io.BytesIO(base64.b64decode(shot["data"]))).convert("RGBA"))
    return frames


def bake_one(job):
    name, size, fps, quality, out_dir = job
    started = time.monotonic()
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        page = browser.new_page(viewport={"width": size, "height": size})
        cdp = page.context.new_cdp_session(page)
        cdp.send("Emulation.setDefaultBackgroundColorOverride", {"color": {"r": 0, "g": 0, "b": 0, "a": 0}})
        frames = capture(page, cdp, (SOURCE / f"{name}.svg").read_text(), size,
                         [i / fps for i in range(round(LOOP_SECONDS * fps))])
        still = capture(page, cdp, (STATIC_SOURCE / f"{name}.svg").read_text(), size, [0])[0]
        browser.close()
    out = Path(out_dir) / f"{name.replace('-', '_')}.webp"
    frames[0].save(out, save_all=True, append_images=frames[1:], duration=round(1000 / fps), loop=0,
                   quality=quality, method=4)
    still.save(out.with_name(out.stem + "_still.webp"), quality=quality, method=4)
    return f"{out.name}: {len(frames)} frames, {out.stat().st_size / 1024:.0f} KiB, {time.monotonic() - started:.0f} s"


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("out_dir", type=Path)
    parser.add_argument("names", nargs="*")
    parser.add_argument("--size", type=int, default=384)
    parser.add_argument("--fps", type=int, default=20)
    parser.add_argument("--quality", type=int, default=85)
    parser.add_argument("--jobs", type=int, default=6)
    args = parser.parse_args()
    args.out_dir.mkdir(parents=True, exist_ok=True)
    names = args.names or sorted(p.stem for p in SOURCE.glob("*.svg"))
    started = time.monotonic()
    with ProcessPoolExecutor(max_workers=args.jobs) as pool:
        for line in pool.map(bake_one, [(n, args.size, args.fps, args.quality, str(args.out_dir)) for n in names]):
            print(line, flush=True)
    print(f"Baked {len(names)} icon(s) in {time.monotonic() - started:.0f} s.")


if __name__ == "__main__":
    main()
