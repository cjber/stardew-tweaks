#!/usr/bin/env python3
"""Build media/icon-400.png as hand-placed 40x40 pixel art scaled 10x with nearest neighbour.

The icon depicts a porcelain teacup filled with dark steeped tea and green tea leaves,
decorated with a cobalt blue fish motif, beside a red-and-white fishing bobber.
Run: python3 scripts/build-icon.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "media" / "icon-400.png"
GRID_SIZE = 40
SCALE = 10

PALETTE = {
    ".": (25, 35, 44, 255),      # plain dark slate background
    "K": (14, 19, 25, 255),      # crisp sprite outline
    # Porcelain teacup
    "W": (242, 237, 226, 255),   # warm cream highlight (restrained)
    "P": (223, 215, 199, 255),   # porcelain light
    "p": (191, 183, 172, 255),   # porcelain mid
    "s": (143, 141, 150, 255),   # porcelain cool shadow
    "S": (93, 96, 112, 255),     # porcelain deep shadow
    # Cobalt blue porcelain fish motif
    "b": (60, 111, 168, 255),    # cobalt lit
    "B": (39, 74, 122, 255),     # cobalt mid
    "N": (26, 49, 84, 255),      # cobalt shaded
    # Dark steeped tea
    "T": (38, 19, 12, 255),      # tea deep dark
    "t": (66, 32, 18, 255),      # tea rich mid
    "a": (110, 57, 27, 255),     # tea warm amber edge
    "A": (158, 93, 49, 255),     # tea restrained surface glint
    # Tea leaves
    "g": (30, 69, 43, 255),      # leaf shadow
    "G": (53, 110, 57, 255),     # leaf mid
    "l": (94, 153, 68, 255),     # leaf light
    "L": (151, 194, 92, 255),    # leaf tip highlight
    # Red fishing bobber
    "r": (105, 25, 31, 255),     # bobber deep red shadow
    "R": (181, 38, 42, 255),     # bobber crimson mid
    "v": (222, 64, 56, 255),     # bobber lit vermilion
    "V": (242, 136, 114, 255),   # bobber restrained highlight
    # Bobber brass eyelet
    "y": (199, 176, 123, 255),   # brass light
    "Y": (122, 106, 75, 255),    # brass shadow
}

# 27x28 hand-placed porcelain teacup with steeped tea, leaves and cobalt fish motif.
TEACUP = [
    "......KKK..................",  # 00
    ".....KLLlKK................",  # 01
    ".....KlLlGGK......KK.......",  # 02
    "......KllLGGK...KKlLK......",  # 03
    ".......KllGGgK.KlLlGK......",  # 04
    "........KKgGGgKglGGKKKK....",  # 05
    ".......KKWWPgGggGgpPPppKK..",  # 06
    "......KWWPPpgGgGGgppppsssK.",  # 07
    ".....KWWPTTTTggTTTTglGTppsK",  # 08
    ".....KWPTttttttttTgGGlTTpsK",  # 09
    ".....KWPTtttaAAaaatggTTTpsK",  # 10
    ".....KWWPTttaaaaaatttTTppsK",  # 11
    "..KKKKWWPPPTTTTTTTTTTPPpssK",  # 12
    ".KWWPPWWWWWWWWWPPPPppppssSK",  # 13
    "KWWKKpWWPPppppppppppppsssSK",  # 14
    "KWP..KPWWPPPPPPPPPPPPpppsSK",  # 15
    "KWP..KPWWPPPPPbBBPPPPpppsSK",  # 16
    "KPp..KPWWPPPbbbBBBBPPNppsSK",  # 17
    "KPp..KPWWPPbPbbbBBBPNNppsSK",  # 18
    ".Kps..KPWPbbbbbBBBNNNPpsSK.",  # 19
    "..Kps.KPWPPbbbbBBBPPNNpsSK.",  # 20
    "...KpssPWWPPPPbBPPPPPNpSK..",  # 21
    "....KKKPWWPPPPPPPPPPPpsSK..",  # 22
    ".......KKPWWPPPPPPPPpsSK...",  # 23
    ".........KPWWPPPPPPpsSK....",  # 24
    "..........KPWWPPPPpsSK.....",  # 25
    ".........KWWPPpppppssSK....",  # 26
    "..........KKKKKKKKKKKK.....",  # 27
]

# 11x14 hand-placed red-and-white fishing bobber with brass eyelet.
# Spaces mark transparent pixels so the bobber overlays the cup cleanly.
BOBBER = [
    "     KK    ",  # 00
    "    KyYK   ",  # 01
    "   KKWpK   ",  # 02
    "  KvvvRRK  ",  # 03
    " KvVVvvRRK ",  # 04
    " KvVvvRRrK ",  # 05
    "KvvvvRRRrrK",  # 06
    "KWWPRRRRrrK",  # 07
    "KWPPPPPrrrK",  # 08
    " KPPpppsSK ",  # 09
    " KPpppsSSK ",  # 10
    "  KpssSSK  ",  # 11
    "   KRrKK   ",  # 12
    "    KK     ",  # 13
]


def stamp(grid: list[list[str]], x: int, y: int, rows: list[str], name: str, transparent: str) -> None:
    width = len(rows[0])
    for dy, row in enumerate(rows):
        if len(row) != width:
            raise SystemExit(f"{name} row {dy} has length {len(row)}, expected {width}")
        for dx, cell in enumerate(row):
            if cell == transparent:
                continue
            if cell not in PALETTE:
                raise SystemExit(f"{name} uses unknown palette key {cell!r} at {dx},{dy}")
            if not (0 <= x + dx < GRID_SIZE and 0 <= y + dy < GRID_SIZE):
                raise SystemExit(f"{name} falls outside the {GRID_SIZE}x{GRID_SIZE} icon at {x + dx},{y + dy}")
            grid[y + dy][x + dx] = cell


def main() -> None:
    grid = [["."] * GRID_SIZE for _ in range(GRID_SIZE)]
    stamp(grid, 3, 6, TEACUP, "teacup", transparent=".")
    stamp(grid, 26, 20, BOBBER, "bobber", transparent=" ")

    canvas = Image.new("RGBA", (GRID_SIZE, GRID_SIZE))
    for y, row in enumerate(grid):
        for x, cell in enumerate(row):
            canvas.putpixel((x, y), PALETTE[cell])

    OUT.parent.mkdir(exist_ok=True)
    icon = canvas.resize((GRID_SIZE * SCALE, GRID_SIZE * SCALE), Image.NEAREST)
    icon.save(OUT)
    print(f"Wrote {OUT} ({icon.width}x{icon.height}, {len(icon.getcolors(1000000))} colours)")


if __name__ == "__main__":
    main()
