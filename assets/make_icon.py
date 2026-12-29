from PIL import Image, ImageDraw
import os

# 生成程序图标：assets/app.png（1024×1024）与 assets/app.ico（多尺寸）
# 用法：python assets/make_icon.py（需要 Pillow）

OUTDIR = os.path.dirname(os.path.abspath(__file__))

S = 1024
img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(img)

# vertical gradient rounded square
top = (59, 130, 246, 255)
bot = (29, 78, 216, 255)
grad = Image.new("RGBA", (1, S))
for y in range(S):
    t = y / (S - 1)
    c = tuple(int(top[i] * (1 - t) + bot[i] * t) for i in range(4))
    grad.putpixel((0, y), c)
grad = grad.resize((S, S))
mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([32, 32, S - 32, S - 32], radius=220, fill=255)
img.paste(grad, (0, 0), mask)

# soft inner highlight at top
hi = Image.new("RGBA", (S, S), (0, 0, 0, 0))
hd = ImageDraw.Draw(hi)
hd.ellipse([-250, -700, S + 250, 420], fill=(255, 255, 255, 38))
img = Image.alpha_composite(img, hi)
d = ImageDraw.Draw(img)

# wifi arcs centered near (512, 720)
cx, cy = 512, 720
for r, w in ((150, 46), (275, 46), (400, 46)):
    d.arc([cx - r, cy - r, cx + r, cy + r], start=225, end=315, fill=(255, 255, 255, 255), width=w)
# dot
d.ellipse([cx - 62, cy - 62, cx + 62, cy + 62], fill=(255, 255, 255, 255))

# small green online dot bottom-right
d.ellipse([790, 790, 940, 940], fill=(255, 255, 255, 255))
d.ellipse([806, 806, 924, 924], fill=(34, 197, 94, 255))

img.save(os.path.join(OUTDIR, "app.png"))
sizes = [(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (24, 24), (16, 16)]
img.save(os.path.join(OUTDIR, "app.ico"), format="ICO", sizes=sizes)
print("icon written", os.path.getsize(os.path.join(OUTDIR, "app.ico")))