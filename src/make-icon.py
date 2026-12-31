"""Draws app.ico: a note with a turned-up corner. Needs Pillow."""
import pathlib
from PIL import Image, ImageDraw

def draw(size):
    k = 8; n = size * k; im = Image.new("RGBA", (n, n)); d = ImageDraw.Draw(im)
    u = n / 32
    a, b, r, f = 3 * u, 29 * u, 6 * u, 10 * u
    mask = Image.new("L", (n, n)); m = ImageDraw.Draw(mask)
    m.rounded_rectangle((a, a, b, b), r, fill=255)
    m.polygon([(b + u, b - f), (b - f, b + u), (b + u, b + u)], fill=0)
    m.polygon([(b, b - f), (b - f, b), (b + u, b + u), (b + u, b - f)], fill=0)
    paper = Image.new("RGBA", (n, n)); p = ImageDraw.Draw(paper)
    for y in range(n):
        t = y / n; p.line((0, y, n, y), fill=(255, int(218 - 34 * t), int(104 - 56 * t), 255))
    im.paste(paper, (0, 0), mask)
    d.polygon([(b, b - f), (b - f, b), (b - f, b - f + 2 * u), (b - f + 2 * u, b - f)], fill=(214, 138, 20, 255))
    d.ellipse((b - f, b - f, b - f + 4 * u, b - f + 4 * u), fill=(214, 138, 20, 255))
    w = 2.6 * u
    for y, x2 in ((11, 23), (17, 17)):
        d.rounded_rectangle((9 * u, y * u - w / 2, x2 * u, y * u + w / 2), w / 2, fill=(92, 62, 10, 255))
    return im.resize((size, size), Image.LANCZOS)

sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
images = [draw(s) for s in sizes]
images[-1].save(pathlib.Path(__file__).with_name("app.ico"), sizes=[(s, s) for s in sizes], append_images=images[:-1])
