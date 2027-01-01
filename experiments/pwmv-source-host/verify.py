"""Validate the fixed SP samples, encode RGB888 and verify a lossless PNG round trip."""
from hashlib import sha256
from pathlib import Path
import sys

from PIL import Image, ImageChops

SIZE = (512, 512)
BACKGROUND = Image.new("RGB", SIZE, (28, 44, 68))
SAMPLES = ("cold", "bench", "rotate", "bench2", "cone", "ragdoll", "actor", "move", "skin", "actor2")


def changed(left, right):
    delta = ImageChops.difference(left, right)
    red, green, blue = delta.split()
    maximum = ImageChops.lighter(red, ImageChops.lighter(green, blue))
    return maximum.width * maximum.height - maximum.histogram()[0]


def check_image(folder, name):
    raw = (folder / f"{name}.rgb").read_bytes()
    if len(raw) != SIZE[0] * SIZE[1] * 3:
        raise ValueError(f"{name}: wrong RGB888 size")
    image = Image.frombytes("RGB", SIZE, raw)
    count = changed(image, BACKGROUND)
    if image.getpixel((0, 0)) != BACKGROUND.getpixel((0, 0)) or not count:
        raise ValueError(f"{name}: missing background or empty frame")
    path = folder / f"{name}.png"
    image.save(path)
    with Image.open(path) as decoded:
        if decoded.size != SIZE or decoded.mode != "RGB" or decoded.tobytes() != raw:
            raise ValueError(f"{name}: invalid PNG round trip")
    print(f"{name:8} foreground={count} rgb_sha256={sha256(raw).hexdigest()}")
    return image


def verify(folder):
    frames = {name: check_image(folder, name) for name in SAMPLES}
    print("cold vs bench", changed(frames["cold"], frames["bench"]))
    for a, b, same in [
        ("bench", "rotate", False), ("bench", "bench2", True),
        ("actor", "move", False), ("actor", "skin", False), ("actor", "actor2", True),
    ]:
        count = changed(frames[a], frames[b])
        print(f"{a} vs {b}: {count} changed pixels")
        if (count == 0) != same:
            raise ValueError(f"{a} vs {b}: unexpected result for this fixed run")


if __name__ == "__main__":
    verify(Path(sys.argv[1]))
