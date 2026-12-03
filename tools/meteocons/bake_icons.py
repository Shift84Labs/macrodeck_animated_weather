"""Bake vendored Meteocons SVG icons (SMIL animation) into seamless animated WebP with transparency.

Macro Deck draws SVG resources as a still PNG, so the animation is stepped here in headless Chromium:
pauseAnimations() then setCurrentTime(t) per frame. Every vendored icon's SMIL durations divide 6 s, so one
6 s loop is seamless.

Usage:
    .venv/bin/python -I tools/meteocons/bake_icons.py <out_dir> [--size 384] [--fps 20] [name ...]
"""

import argparse
import io
import time
from pathlib import Path

from PIL import Image
from playwright.sync_api import sync_playwright

LOOP_SECONDS = 6.0
SOURCE = Path(__file__).with_name("fill")
STATIC_SOURCE = Path(__file__).with_name("fill_static")


def frames_for(page, svg_text, size, fps):
    page.set_content(
        "<style>html,body{margin:0;background:transparent}svg{display:block}</style>" + svg_text)
    page.evaluate(f"() => {{ const s = document.querySelector('svg'); s.setAttribute('width', {size});"
                  f" s.setAttribute('height', {size}); s.pauseAnimations(); }}")
    svg = page.locator("svg").first
    frames = []
    for i in range(round(LOOP_SECONDS * fps)):
        page.evaluate(f"() => document.querySelector('svg').setCurrentTime({i / fps})")
        frames.append(Image.open(io.BytesIO(svg.screenshot(omit_background=True))).convert("RGBA"))
    return frames


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("out_dir", type=Path)
    parser.add_argument("names", nargs="*")
    parser.add_argument("--size", type=int, default=384)
    parser.add_argument("--fps", type=int, default=20)
    parser.add_argument("--quality", type=int, default=85)
    args = parser.parse_args()
    args.out_dir.mkdir(parents=True, exist_ok=True)
    names = args.names or sorted(p.stem for p in SOURCE.glob("*.svg"))

    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        page = browser.new_page(viewport={"width": args.size, "height": args.size})
        for name in names:
            started = time.monotonic()
            frames = frames_for(page, (SOURCE / f"{name}.svg").read_text(), args.size, args.fps)
            out = args.out_dir / f"{name.replace('-', '_')}.webp"
            frames[0].save(out, save_all=True, append_images=frames[1:], duration=round(1000 / args.fps),
                           loop=0, quality=args.quality, method=6)
            still = frames_for(page, (STATIC_SOURCE / f"{name}.svg").read_text(), args.size, 1)[0]
            still.save(out.with_name(out.stem + "_static.png"), optimize=True)
            print(f"{out.name}: {len(frames)} frames, {out.stat().st_size / 1024:.0f} KiB, "
                  f"{time.monotonic() - started:.0f} s")
        browser.close()


if __name__ == "__main__":
    main()
