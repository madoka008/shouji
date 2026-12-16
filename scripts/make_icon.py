"""Generate the ShouJi application icon (multi-size .ico + 256px preview PNG)."""
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "assets"
ASSETS.mkdir(exist_ok=True)

SIZE = 1024
ACCENT = (217, 102, 61, 255)
PAPER = (255, 250, 243, 255)


def rounded_rect(draw, box, radius, fill):
    draw.rounded_rectangle(box, radius=radius, fill=fill)


img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
draw = ImageDraw.Draw(img)

# Warm rounded tile
rounded_rect(draw, (34, 34, SIZE - 34, SIZE - 34), 250, ACCENT)

# A slightly tilted paper sheet
paper = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
pd = ImageDraw.Draw(paper)
rounded_rect(pd, (285, 220, 700, 800), 42, PAPER)
line_color = ACCENT
for y, x2 in ((390, 640), (505, 610), (620, 555)):
    pd.line((350, y, x2, y), fill=line_color, width=36)
paper = paper.rotate(-8, resample=Image.Resampling.BICUBIC, center=(512, 512))
img.alpha_composite(paper)

# Small pencil stroke crossing the lower-right corner
draw.line((520, 760, 790, 480), fill=(172, 73, 42, 255), width=62)
draw.line((505, 775, 545, 735), fill=PAPER, width=35)

img.save(ASSETS / "app-icon-256.png")
img.resize((256, 256), Image.Resampling.LANCZOS).save(
    ASSETS / "app.ico",
    sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)],
)
print("icon written:", ASSETS / "app.ico")
