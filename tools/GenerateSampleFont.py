#!/usr/bin/env python3
"""Generate the samples' interim HUD font: a BMFont text .fnt plus a PNG atlas.

Run from the repository root:

    python3 tools/GenerateSampleFont.py

Writes `samples/Duack.Sample.Desktop/Content/Fonts/hud.fnt` and `hud.png`:
the full printable ASCII set (32-126), white glyphs on transparency, rendered
with Pillow's bundled Aileron Regular (SIL OFL 1.1) at a fixed size. The output
is deterministic for a given Pillow version.

This is the stand-in for the real KernSmith-generated atlas (see #161 and the
sample portfolio's tracking issue): when the real label set is generated, drop
it in as the same two files - the .fnt format is identical BMFont text - and
re-run the sample test suite, which pins the atlas against every string the
samples render.

Behavior tests: none (the generator is offline tooling); the C# side is pinned
by tests/Duack.Sample.Tests/BmFontTests.cs, including a test that regenerating
for the sample strings stays covered.
"""

from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

CHARSET = [chr(c) for c in range(32, 127)]
PADDING = 2
PAGE_WIDTH = 256


def generate(size: int) -> tuple[str, Image.Image]:
    font = ImageFont.load_default(size=size)
    ascent, descent = font.getmetrics()

    cells: dict[str, tuple[int, int, int, int, int, int, int]] = {}
    x, y, row_height = 0, 0, 0
    for char in CHARSET:
        left, top, right, bottom = font.getbbox(char)
        width, height = right - left, bottom - top
        if width < 1 or height < 1:
            cells[char] = (0, 0, 0, 0, 0, 0, round(font.getlength(char)))
            continue
        if x + width + PADDING > PAGE_WIDTH:
            x, y, row_height = 0, y + row_height + PADDING, 0
        cells[char] = (x, y, width, height, left, top, round(font.getlength(char)))
        x += width + PADDING
        row_height = max(row_height, height)

    page_height = y + row_height
    image = Image.new("RGBA", (PAGE_WIDTH, max(page_height, 1)), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    for char, (cx, cy, width, height, xoffset, yoffset, _) in cells.items():
        if width < 1 or height < 1:
            continue
        draw.text((cx - xoffset, cy - yoffset), char, font=font, fill=(255, 255, 255, 255))

    lines = [
        f"info face=Aileron size={size} bold=0 italic=0 charset=\"\" unicode=1 stretchH=100 smooth=1 aa=1 padded=0",
        f"common lineHeight={ascent + descent} base={ascent} scaleW={PAGE_WIDTH} scaleH={max(page_height, 1)} pages=1 packed=0",
        'page id=0 file="hud.png"',
        f"chars count={len(CHARSET)}",
    ]
    for char in CHARSET:
        cx, cy, width, height, xoffset, yoffset, xadvance = cells[char]
        lines.append(
            f"char id={ord(char)} x={cx} y={cy} width={width} height={height} "
            f"xoffset={xoffset} yoffset={yoffset} xadvance={xadvance} page=0 chnl=15"
        )
    return "\n".join(lines) + "\n", image


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--size", type=int, default=20, help="glyph pixel size (default 20)")
    parser.add_argument(
        "--out",
        default="samples/Duack.Sample.Desktop/Content/Fonts",
        help="output directory for hud.fnt and hud.png",
    )
    args = parser.parse_args()

    text, image = generate(args.size)
    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    (out / "hud.fnt").write_text(text, encoding="utf-8", newline="\n")
    image.save(out / "hud.png")
    print(f"wrote {out / 'hud.fnt'} and {out / 'hud.png'} ({image.width}x{image.height}, {len(CHARSET)} glyphs)")


if __name__ == "__main__":
    main()
