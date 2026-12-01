"""Bake the board paint's original profile and OFL font into a coverage atlas."""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[2]
CELL = 128
SCALE = 3
FONT = ROOT / "Assets/Fonts/Resources/UI/YesterdayConvoyUI-Bold.ttf"
OUTPUT = ROOT / "Assets/Art/Materials/Resources/FormationPopulationPaintAtlas.png"


def head_mask():
    # Angular white silhouette traced from the approved preview, in ground-plane coordinates.
    outline = [
        (16, 76), (29, 60), (31, 42), (39, 29), (52, 20), (67, 16),
        (82, 18), (95, 24), (106, 25), (113, 36), (110, 47), (100, 48),
        (101, 61), (106, 72), (98, 78), (98, 86), (92, 92), (79, 92),
        (79, 102), (86, 111), (49, 111), (35, 105), (45, 88), (44, 78),
        (38, 84), (33, 77), (24, 81), (25, 74),
    ]
    hair_cut = [(42, 78), (51, 68), (59, 70), (66, 61), (80, 56), (99, 47),
                (95, 55), (81, 62), (69, 66), (60, 76), (53, 74), (48, 84)]
    mask = Image.new("L", (CELL * SCALE, CELL * SCALE))
    draw = ImageDraw.Draw(mask)
    for points, color in ((outline, 255), (hair_cut, 0)):
        draw.polygon([(x * SCALE, y * SCALE) for x, y in points], fill=color)
    return mask.resize((CELL, CELL), Image.Resampling.LANCZOS)


def digit_mask(glyph):
    size = 111 if glyph == "/" else 142
    font = ImageFont.truetype(str(FONT), size * SCALE)
    xmin, ymin, xmax, ymax = font.getbbox(glyph)
    width, height = xmax - xmin, ymax - ymin
    mask = Image.new("L", (CELL * SCALE, CELL * SCALE))
    position = ((mask.width - width) // 2 - xmin, (mask.height - height) // 2 - ymin)
    ImageDraw.Draw(mask).text(position, glyph, fill=255, font=font)
    return mask.resize((CELL, CELL), Image.Resampling.LANCZOS)


def arrow_mask():
    outline = [(64, 10), (120, 56), (89, 56), (89, 118),
               (39, 118), (39, 56), (8, 56)]
    mask = Image.new("L", (CELL * SCALE, CELL * SCALE))
    ImageDraw.Draw(mask).polygon([(x * SCALE, y * SCALE) for x, y in outline], fill=255)
    return mask.resize((CELL, CELL), Image.Resampling.LANCZOS)


def main():
    atlas = Image.new("L", (4 * CELL, 4 * CELL))
    for index, glyph in enumerate("0123456789/H"):
        mask = head_mask() if glyph == "H" else digit_mask(glyph)
        atlas.paste(mask, ((index % 4) * CELL, (index // 4) * CELL))
    atlas.paste(arrow_mask(), (0, 3 * CELL))
    atlas.save(OUTPUT, optimize=True)


if __name__ == "__main__":
    main()
