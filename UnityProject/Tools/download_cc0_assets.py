#!/usr/bin/env python3
"""Fetch a small, pinned CC0 asset subset for the Keko Simulator Android build.

Sources:
- Kenney City Kit Suburban (CC0): mirrored in petroulacl/fps-buildings-env-kit.
- ambientCG PBR maps (CC0): mirrored in the same repository.
Only selected mobile-sized FBX and 2K JPG maps are downloaded.
"""
from pathlib import Path
from urllib.request import urlopen
from urllib.parse import quote

BASE = "https://raw.githubusercontent.com/petroulacl/fps-buildings-env-kit/main/"
ROOT = Path("UnityProject/Assets/Resources")
CITY = ROOT / "Environment/City"
REAL = ROOT / "Textures/Real"

FILES = []
for name in "abcdefghijk":
    FILES.append((f"buildings/kenney-city-kit-suburban/Models/FBX format/building-type-{name}.fbx",
                  CITY / f"building-type-{name}.fbx"))
for name in ("tree-large", "tree-small", "planter", "fence"):
    FILES.append((f"buildings/kenney-city-kit-suburban/Models/FBX format/{name}.fbx",
                  CITY / f"{name}.fbx"))
FILES.append(("buildings/kenney-city-kit-suburban/Models/FBX format/Textures/colormap.png",
              CITY / "Textures/colormap.png"))
FILES.append(("buildings/kenney-city-kit-suburban/License.txt",
              CITY / "KENNEY-LICENSE.txt"))

materials = {
    "Asphalt021_2K-JPG": ("Asphalt021",),
    "Bricks066_2K-JPG": ("Bricks066",),
    "Concrete012_2K-JPG": ("Concrete012",),
    "Grass004_2K-JPG": ("Grass004",),
    "Road001_2K-JPG": ("Road001",),
    "Ground037_2K-JPG": ("Ground037",),
}
for folder, (stem,) in materials.items():
    for suffix in ("Color", "NormalGL", "Roughness"):
        ext = "jpg"
        src = f"environment/ground-textures/ambientcg/{folder}/{stem}_2K-JPG_{suffix}.{ext}"
        dst = REAL / f"{stem}_{suffix}.{ext}"
        FILES.append((src, dst))

for source, destination in FILES:
    destination.parent.mkdir(parents=True, exist_ok=True)
    if destination.exists() and destination.stat().st_size > 100:
        continue
    url = BASE + quote(source, safe="/")
    try:
        with urlopen(url, timeout=45) as response:
            data = response.read()
        if len(data) < 100:
            raise RuntimeError(f"unexpectedly small file ({len(data)} bytes)")
        destination.write_bytes(data)
        print(f"Downloaded {destination} ({len(data)} bytes)")
    except Exception as exc:
        raise SystemExit(f"Asset download failed: {url}: {exc}")
print(f"Prepared {len(FILES)} CC0 asset files.")
