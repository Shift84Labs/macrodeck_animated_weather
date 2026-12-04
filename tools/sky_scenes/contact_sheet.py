"""Render a contact sheet: one still per sky scene, with its Meteocons icon and sample text, for review.

Usage:
    .venv/bin/python -I tools/sky_scenes/contact_sheet.py <out.png> [--t 1.5]
"""

import argparse
from pathlib import Path

from playwright.sync_api import sync_playwright

HERE = Path(__file__).parent
ICONS = HERE.parent / "meteocons" / "fill_static"

# scene -> (label, icon, sample temperature)
SHEET = [
    ("clear-day", "Clear", "clear-day", "72"), ("clear-night", "Clear", "clear-night", "51"),
    ("mainly-clear-day", "Mainly clear", "mostly-clear-day", "70"), ("mainly-clear-night", "Mainly clear", "mostly-clear-night", "50"),
    ("partly-cloudy-day", "Partly cloudy", "partly-cloudy-day", "68"), ("partly-cloudy-night", "Partly cloudy", "partly-cloudy-night", "49"),
    ("overcast-day", "Overcast", "overcast-day", "58"), ("overcast-night", "Overcast", "overcast-night", "47"),
    ("fog-day", "Fog", "fog-day", "45"), ("fog-night", "Fog", "fog-night", "41"),
    ("drizzle-day", "Drizzle", "overcast-day-drizzle", "55"), ("drizzle-night", "Drizzle", "overcast-night-drizzle", "48"),
    ("rain-day", "Rain", "overcast-day-rain", "54"), ("rain-night", "Rain", "overcast-night-rain", "47"),
    ("snow-day", "Snow", "snow", "29"), ("snow-night", "Snow", "snow", "24"),
    ("storm-day", "Thunderstorm", "thunderstorms-day-rain", "66"), ("storm-night", "Thunderstorm", "thunderstorms-night-rain", "61"),
    ("plain-day", "Unknown", "not-available", "--"), ("plain-night", "Unknown", "not-available", "--"),
]
TILE = 252  # two deck cells of reference size, so text and icon read as they would on a 2x2 widget


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("out", type=Path)
    parser.add_argument("--t", type=float, default=1.5, help="scene time of the still, in scene seconds")
    args = parser.parse_args()
    tiles = []
    for scene, label, icon, temp in SHEET:
        svg = (ICONS / f"{icon}.svg").read_text()
        tiles.append(f'''<div class="tile"><canvas data-scene="{scene}" width="{TILE * 2}" height="{TILE * 2}"></canvas>
<div class="icon">{svg}</div><div class="txt"><div class="t">{temp}°</div><div class="c">{label}</div></div>
<div class="name">{scene}</div></div>''')
    html = f'''<style>
body{{margin:0;padding:16px;background:#16181d;font-family:"Segoe UI",Arial,sans-serif;color:#fff;width:{(TILE + 12) * 4 + 20}px}}
.grid{{display:grid;grid-template-columns:repeat(4,{TILE}px);gap:12px}}
.tile{{position:relative;width:{TILE}px;height:{TILE}px;border-radius:24px;overflow:hidden}}
canvas{{width:100%;height:100%;display:block}}
.icon{{position:absolute;right:6px;top:6px;width:46%;height:46%}} .icon svg{{width:100%;height:100%}}
.txt{{position:absolute;left:16px;top:14px;text-shadow:0 1px 6px #0007}}
.t{{font-size:64px;font-weight:300;line-height:1}} .c{{font-size:19px;margin-top:4px}}
.name{{position:absolute;left:0;right:0;bottom:0;padding:6px 12px;font-size:12px;background:#0008;font-family:monospace}}
</style><div class="grid">{"".join(tiles)}</div>'''
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        page = browser.new_page(viewport={"width": (TILE + 12) * 4 + 40, "height": 800}, device_scale_factor=1)
        page.set_content(html)
        page.add_script_tag(path=str(HERE / "scenes.js"))
        page.evaluate(f"""() => document.querySelectorAll('canvas[data-scene]').forEach(c =>
            drawScene(c.dataset.scene, c.getContext('2d'), c.width, c.height, {args.t}, {args.t * 2}))""")
        page.locator(".grid").screenshot(path=str(args.out))
        browser.close()
    print(f"Wrote {args.out}")


if __name__ == "__main__":
    main()
