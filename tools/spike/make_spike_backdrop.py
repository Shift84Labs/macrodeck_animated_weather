"""Stage 2 spike: one animated sky backdrop, as GIF and WebP, to prove a widget can loop it.

Throwaway. The real generator arrives in Stage 4. Usage:
    .venv/bin/python -I tools/spike/make_spike_backdrop.py <output_dir> [scale]
"""

import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

CELL = 120
GAP = 12
COLUMNS, ROWS = 3, 4
FRAMES = 48
FRAME_MS = 125  # 48 x 125 ms = a 6 second loop


def tile_size(scale):
    width = COLUMNS * CELL + (COLUMNS - 1) * GAP
    height = ROWS * CELL + (ROWS - 1) * GAP
    return width * scale, height * scale


def sky_gradient(width, height):
    top, bottom = (40, 110, 200), (140, 195, 240)
    sky = Image.new("RGB", (width, height))
    draw = ImageDraw.Draw(sky)
    for y in range(height):
        t = y / (height - 1)
        draw.line([(0, y), (width, y)], fill=tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)))
    return sky


def cloud_layer(width, height, puffs, blur):
    layer = Image.new("L", (width, height), 0)
    draw = ImageDraw.Draw(layer)
    for cx, cy, r in puffs:
        draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=255)
    return layer.filter(ImageFilter.GaussianBlur(blur))


def make_frames(scale):
    width, height = tile_size(scale)
    sky = sky_gradient(width, height)
    s = scale
    clouds = [
        # (puffs relative to cloud origin, y, laps per loop, opacity). Whole laps keep the loop seamless.
        ([(0, 0, 34 * s), (40 * s, -12 * s, 42 * s), (85 * s, 0, 32 * s), (42 * s, 14 * s, 36 * s)], 120 * s, 1, 235),
        ([(0, 0, 22 * s), (28 * s, -8 * s, 28 * s), (56 * s, 0, 20 * s)], 300 * s, 2, 200),
    ]
    frames = []
    for i in range(FRAMES):
        frame = sky.copy()
        for puffs, y, laps, alpha in clouds:
            shift = (i / FRAMES) * laps * width
            placed = []
            for copy in (-width, 0):
                for px, py, r in puffs:
                    placed.append((px + shift + copy, py + y, r))
            mask = cloud_layer(width, height, placed, 6 * scale)
            mask = mask.point(lambda v, a=alpha: v * a // 255)
            frame.paste((255, 255, 255), (0, 0), mask)
        # Darker band at the top so the white temperature text stays readable.
        band = Image.new("L", (width, height), 0)
        band_draw = ImageDraw.Draw(band)
        for y in range(height // 3):
            band_draw.line([(0, y), (width, y)], fill=round(110 * (1 - y / (height // 3))))
        frame.paste((0, 0, 0), (0, 0), band)
        frames.append(frame)
    return frames


def main():
    out_dir = Path(sys.argv[1])
    scale = int(sys.argv[2]) if len(sys.argv) > 2 else 1
    out_dir.mkdir(parents=True, exist_ok=True)
    frames = make_frames(scale)
    gif_path = out_dir / "spike_sky.gif"
    webp_path = out_dir / "spike_sky.webp"
    frames[0].save(gif_path, save_all=True, append_images=frames[1:], duration=FRAME_MS, loop=0, optimize=True)
    frames[0].save(webp_path, save_all=True, append_images=frames[1:], duration=FRAME_MS, loop=0, quality=80, method=6)
    for path in (gif_path, webp_path):
        print(f"{path.name}: {frames[0].size[0]}x{frames[0].size[1]}, {FRAMES} frames, {path.stat().st_size:,} bytes")


if __name__ == "__main__":
    main()
