import numpy as np
from PIL import Image, ImageDraw
BG = (162, 204, 130, 255)
def sheet(frames, path, S=3, cols=8, labels=None):
    n = len(frames)
    rows = (n + cols - 1) // cols
    out = Image.new('RGBA', (96 * S * min(cols, n), (96 * S + 14) * rows), BG)
    d = ImageDraw.Draw(out)
    for k, f in enumerate(frames):
        x, y = (k % cols) * 96 * S, (k // cols) * (96 * S + 14)
        out.alpha_composite(Image.fromarray(f).resize((96 * S, 96 * S), Image.NEAREST), (x, y))
        d.text((x + 4, y + 96 * S + 1), labels[k] if labels else str(k), fill=(0, 0, 0))
    out.save(path)
    return path
