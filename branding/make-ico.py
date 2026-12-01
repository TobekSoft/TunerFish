#!/usr/bin/env python3
"""Packs the icon PNGs (16-256 px) into src/TunerFish.Desktop/tunerfish.ico, the Windows exe icon.
Each size is stored as the PNG itself (Windows Vista and later read that), so nothing is resampled.
Run again after re-exporting the PNGs:  python3 branding/make-ico.py"""
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ICONS = ROOT / "src/TunerFish.Desktop/Assets/icon"
OUT = ROOT / "src/TunerFish.Desktop/tunerfish.ico"
SIZES = [16, 24, 32, 48, 64, 128, 256]  # an .ico stops at 256

pngs = [(ICONS / f"tunerfish-{size}.png").read_bytes() for size in SIZES]
header = struct.pack("<HHH", 0, 1, len(pngs))
offset = len(header) + 16 * len(pngs)
entries = b""
for size, png in zip(SIZES, pngs):
    # width, height (0 = 256), colours, reserved, planes, bits per pixel, data size, data offset
    entries += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(png), offset)
    offset += len(png)
OUT.write_bytes(header + entries + b"".join(pngs))
print(f"Wrote {OUT.relative_to(ROOT)} ({', '.join(map(str, SIZES))} px)")
