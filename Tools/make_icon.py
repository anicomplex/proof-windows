"""把 make_icon.mjs 生成的 PNG 合成 Assets/app.ico。用法：node make_icon.mjs 目录 && python3 make_icon.py 目录"""
import struct, sys, io
from pathlib import Path
from PIL import Image
src, sizes = Path(sys.argv[1]), [16, 20, 24, 32, 40, 48, 64, 128, 256]
def bmp(im):
    w, h = im.size; px = im.transpose(Image.FLIP_TOP_BOTTOM).tobytes("raw", "BGRA")
    return struct.pack("<IiiHHIIiiII", 40, w, h * 2, 1, 32, 0, len(px), 0, 0, 0, 0) + px + bytes(((w + 31) // 32 * 4) * h)
def png(im): b = io.BytesIO(); im.save(b, "PNG"); return b.getvalue()
data = [(s, (png if s == 256 else bmp)(Image.open(src / f"{s}.png").convert("RGBA"))) for s in sizes]
head, at = struct.pack("<HHH", 0, 1, len(data)), 6 + 16 * len(data)
for s, d in data: head += struct.pack("<BBBBHHII", s % 256, s % 256, 0, 0, 1, 32, len(d), at); at += len(d)
(Path(__file__).parent.parent / "Assets/app.ico").write_bytes(head + b"".join(d for _, d in data))
