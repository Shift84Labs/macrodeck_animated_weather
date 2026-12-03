"""Bake the canvas sky scenes in scenes.js into seamless animated WebP files.

Each frame is drawn by the same drawScene(name, ctx, w, h, t, rt) the preview page uses, in headless
Chromium. One loop is LOOP_SECONDS of real time: scene time t covers exactly one scene PERIOD (so the scene
runs at SCENE_SPEED), and rain time rt runs at real speed, which makes a whole number of rain laps.

Usage:
    .venv/bin/python -I tools/sky_scenes/bake_scenes.py <out_dir> --scene rain-day --size 1024x512 --fps 20
"""

import argparse
import base64
import io
import time
from pathlib import Path

from PIL import Image
from playwright.sync_api import sync_playwright

SCENE_PERIOD = 6.0
SCENE_SPEED = 0.5
LOOP_SECONDS = SCENE_PERIOD / SCENE_SPEED
SCENES_JS = Path(__file__).with_name("scenes.js")


def render_frames(page, scene, width, height, fps):
    page.set_content(f'<canvas id="c" width="{width}" height="{height}"></canvas>')
    page.add_script_tag(path=str(SCENES_JS))
    count = round(LOOP_SECONDS * fps)
    frames = []
    for i in range(count):
        real = i / fps
        data_url = page.evaluate(
            "([name, t, rt]) => { const c = document.getElementById('c');"
            " drawScene(name, c.getContext('2d'), c.width, c.height, t, rt); return c.toDataURL('image/png'); }",
            [scene, real * SCENE_SPEED, real],
        )
        frames.append(Image.open(io.BytesIO(base64.b64decode(data_url.split(",", 1)[1]))).convert("RGB"))
    return frames


def save_webp(frames, path, fps, quality):
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=round(1000 / fps), loop=0,
                   quality=quality, method=6)
    return path.stat().st_size


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("out_dir", type=Path)
    parser.add_argument("--scene", action="append", required=True)
    parser.add_argument("--size", action="append", required=True, help="WIDTHxHEIGHT, repeatable")
    parser.add_argument("--fps", action="append", type=int, required=True)
    parser.add_argument("--quality", type=int, default=75)
    args = parser.parse_args()
    args.out_dir.mkdir(parents=True, exist_ok=True)

    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        page = browser.new_page()
        for scene in args.scene:
            for size in args.size:
                width, height = (int(v) for v in size.split("x"))
                for fps in args.fps:
                    started = time.monotonic()
                    frames = render_frames(page, scene, width, height, fps)
                    out = args.out_dir / f"{scene.replace('-', '_')}_{width}x{height}_{fps}fps.webp"
                    size_bytes = save_webp(frames, out, fps, args.quality)
                    frames[0].save(out.with_suffix(".png"))
                    print(f"{out.name}: {len(frames)} frames, {size_bytes / 1048576:.2f} MiB, "
                          f"{time.monotonic() - started:.0f} s")
        browser.close()


if __name__ == "__main__":
    main()
