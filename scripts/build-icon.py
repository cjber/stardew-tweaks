#!/usr/bin/env python3
"""Build media/icon-400.png as hand-placed 25x25 pixel art scaled 16x with nearest neighbour.

The icon is one subject on a plain background: a full-grown tea bush.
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
    "y": (236, 226, 150, 255),   # new leaf tip
}

BUSH = [
    "......dddddddd.......",
    "....ddmmmllllmmdd....",
    "...dmmllllhhhllmmd...",
    "..dmllhhhhhhhhllmmd..",
    ".dmllhhhyhllhhhhllmd.",
    ".dmlhhhlllllhhhyhlmd.",
    "dmllhhllmmllllhhhllmd",
    "dmllhllmmmmllllllllmd",
    "dmlllllmmdmmmlllllmmd",
    "dmmllllmmmmdmmllllmmd",
    "dmmlllmmmmmmmmmlllmmd",
    ".dmmllmmmmdmmmmllmmd.",
    ".dmmmmmmmmmmmmmmmmmd.",
    "..dmmmmmmmmmmmmmmmd..",
    "...ddmmmmmmmmmmmdd...",
    ".....ddddbbbddddd....",
    "........bbBbb........",
    "........bBBbb........",
    ".......bbBBbbb.......",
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
    stamp(grid, 2, 3, BUSH, "bush")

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
