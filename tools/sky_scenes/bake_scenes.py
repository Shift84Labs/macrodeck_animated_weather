"""Bake the canvas sky scenes in scenes.js into seamless animated WebP files.

Each frame is drawn by the same drawScene(name, ctx, w, h, t, rt) the preview page uses, in headless
Chromium. One loop is LOOP_SECONDS of real time: scene time t covers exactly one scene PERIOD (so the scene
runs at SCENE_SPEED), and rain time rt runs at real speed, which makes a whole number of rain laps.

Frames leave the browser as quality 100 JPEG screenshots (about 15x faster than canvas PNG) and are encoded
with WebP method 4 (about 24x faster than method 6 for about 5% larger files). Files bake in parallel.

Usage:
    .venv/bin/python -I tools/sky_scenes/bake_scenes.py <out_dir> --scene rain-day --size 768x768 [--fps 20]
        [--quality 75] [--jobs 6] [--still]
    --scene all bakes every scene in scenes.js.
"""

import argparse
import base64
import io
import time
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

from PIL import Image
from playwright.sync_api import sync_playwright

SCENE_PERIOD = 6.0
SCENE_SPEED = 0.5
LOOP_SECONDS = SCENE_PERIOD / SCENE_SPEED
SCENES_JS = Path(__file__).with_name("scenes.js")


def bake_one(job):
    scene, width, height, fps, quality, out_dir, still = job
    started = time.monotonic()
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        page = browser.new_page(viewport={"width": width, "height": height})
        page.set_content(f'<style>html,body{{margin:0}}</style><canvas id="c" width="{width}" height="{height}"></canvas>')
        page.add_script_tag(path=str(SCENES_JS))
        cdp = page.context.new_cdp_session(page)
        frames = []
        count = 1 if still else round(LOOP_SECONDS * fps)
        for i in range(count):
            real = i / fps
            page.evaluate("([name, t, rt]) => { const c = document.getElementById('c');"
                          " drawScene(name, c.getContext('2d'), c.width, c.height, t, rt); }",
                          [scene, real * SCENE_SPEED, real])
            shot = cdp.send("Page.captureScreenshot", {"format": "jpeg", "quality": 100,
                            "clip": {"x": 0, "y": 0, "width": width, "height": height, "scale": 1}})
            frames.append(Image.open(io.BytesIO(base64.b64decode(shot["data"]))).convert("RGB"))
        browser.close()
    stem = f"{scene.replace('-', '_')}_{width}x{height}"
    if still:
        out = Path(out_dir) / f"{stem}_still.webp"
        frames[0].save(out, quality=quality, method=4)
    else:
        out = Path(out_dir) / f"{stem}.webp"
        frames[0].save(out, save_all=True, append_images=frames[1:], duration=round(1000 / fps), loop=0,
                       quality=quality, method=4)
    return f"{out.name}: {len(frames)} frames, {out.stat().st_size / 1048576:.2f} MiB, {time.monotonic() - started:.0f} s"


def scene_names():
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        page = browser.new_page()
        page.add_script_tag(path=str(SCENES_JS))
        names = page.evaluate("() => Object.keys(SCENES)")
        browser.close()
    return names


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("out_dir", type=Path)
    parser.add_argument("--scene", action="append", required=True)
    parser.add_argument("--size", action="append", required=True, help="WIDTHxHEIGHT, repeatable")
    parser.add_argument("--fps", type=int, default=20)
    parser.add_argument("--quality", type=int, default=75)
    parser.add_argument("--jobs", type=int, default=6)
    parser.add_argument("--still", action="store_true", help="one frame per scene, for contact sheets")
    args = parser.parse_args()
    args.out_dir.mkdir(parents=True, exist_ok=True)
    scenes = scene_names() if args.scene == ["all"] else args.scene
    jobs = [(scene, *(int(v) for v in size.split("x")), args.fps, args.quality, str(args.out_dir), args.still)
            for scene in scenes for size in args.size]
    started = time.monotonic()
    with ProcessPoolExecutor(max_workers=args.jobs) as pool:
        for line in pool.map(bake_one, jobs):
            print(line, flush=True)
    print(f"Baked {len(jobs)} file(s) in {time.monotonic() - started:.0f} s.")


if __name__ == "__main__":
    main()
