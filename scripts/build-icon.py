#!/usr/bin/env python3
"""Build media/icon-400.png as hand-placed 25x25 pixel art scaled 16x with nearest neighbour.

The icon shows the bundle's two subjects on a plain background: a tea bush on the
left and a fishing bobber on a line on the right.
Run: python3 scripts/build-icon.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "media" / "icon-400.png"

PALETTE = {
    ".": (44, 66, 78, 255),      # plain slate background
    "d": (35, 78, 46, 255),      # leaf shadow
    "m": (54, 117, 58, 255),     # leaf mid
    "l": (96, 157, 72, 255),     # leaf light
    "h": (154, 199, 96, 255),    # leaf highlight
    "b": (110, 72, 42, 255),     # stem
    "B": (67, 43, 29, 255),      # stem shadow
    "r": (196, 58, 48, 255),     # bobber red
    "R": (238, 110, 88, 255),    # bobber red highlight
    "w": (242, 238, 222, 255),   # bobber white
    "g": (184, 186, 176, 255),   # bobber white shade
    "k": (38, 34, 32, 255),      # bobber outline and line
}

BUSH = [
    "....ddmmdd...",
    "..ddmllllmmd.",
    ".dmllhhhhllmd",
    ".dmllhhhlllmd",
    ".dmllhhlllmmd",
    "dmllllmmllmmd",
    "dmmlllmmddmmd",
    ".dmmllmmddmmd",
    "..dmmmmddmmd.",
    "...ddmmddmd..",
    "....dbbbd....",
    "....bBBbb....",
    "...bbBBbb....",
]

BOBBER = [
    "..kkk..",
    ".krrrk.",
    "krRRrrk",
    "krRrrrk",
    "krrrrrk",
    "kwwwwwk",
    "kwggggk",
    ".kwwgk.",
    "..kkk..",
]


def stamp(grid: list[list[str]], x: int, y: int, rows: list[str], name: str) -> None:
    for dy, row in enumerate(rows):
        for dx, cell in enumerate(row):
            if cell == ".":
                continue
            if not (0 <= x + dx < 25 and 0 <= y + dy < 25):
                raise SystemExit(f"{name} falls outside the 25x25 icon at {x + dx},{y + dy}")
            grid[y + dy][x + dx] = cell


def main() -> None:
    grid = [["."] * 25 for _ in range(25)]
    stamp(grid, 2, 8, BUSH, "bush")
    stamp(grid, 19, 1, ["k"] * 7, "line")
    stamp(grid, 16, 8, BOBBER, "bobber")

    canvas = Image.new("RGBA", (25, 25))
    for y, row in enumerate(grid):
        for x, cell in enumerate(row):
            canvas.putpixel((x, y), PALETTE[cell])
    OUT.parent.mkdir(exist_ok=True)
    icon = canvas.resize((400, 400), Image.NEAREST)
    icon.save(OUT)
    print(f"Wrote {OUT} ({icon.width}x{icon.height}, {len(icon.getcolors(1000000))} colours)")


if __name__ == "__main__":
    main()
