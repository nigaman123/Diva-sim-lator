#!/usr/bin/env python3
"""Fetch pinned CC0 city, modular-building and PBR assets for the Keko Simulator Android build.

Sources:
- Kenney City Kit Suburban (CC0): mirrored in petroulacl/fps-buildings-env-kit.
- ambientCG PBR maps (CC0): mirrored in the same repository.
The suburban set, complete modular-building FBX kit and selected 2K JPG maps are downloaded.
"""
from pathlib import Path
from urllib.request import urlopen
from urllib.parse import quote
from zipfile import ZipFile

BASE = "https://raw.githubusercontent.com/petroulacl/fps-buildings-env-kit/main/"
ROOT = Path("UnityProject/Assets/Resources")
CITY = ROOT / "Environment/City"
REAL = ROOT / "Textures/Real"

FILES = []
for name in "abcdefghijklmnopqrstu":
    FILES.append((f"buildings/kenney-city-kit-suburban/Models/FBX format/building-type-{name}.fbx",
                  CITY / f"building-type-{name}.fbx"))
for name in (
    "tree-large", "tree-small", "planter", "fence",
    "driveway-long", "driveway-short",
    "fence-1x2", "fence-1x3", "fence-1x4",
    "fence-2x2", "fence-2x3", "fence-3x2", "fence-3x3", "fence-low",
    "path-long", "path-short", "path-stones-long", "path-stones-messy", "path-stones-short"
):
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
    "Metal063_2K-JPG": ("Metal063",),
}
for folder, (stem,) in materials.items():
    for suffix in ("Color", "NormalGL", "Roughness"):
        ext = "jpg"
        src = f"environment/ground-textures/ambientcg/{folder}/{stem}_2K-JPG_{suffix}.{ext}"
        dst = REAL / f"{stem}_{suffix}.{ext}"
        FILES.append((src, dst))


# Kenney Modular Buildings (CC0): import the complete FBX kit, including
# sample houses/towers, modular wall/window/door pieces and roof variants.
MODULAR_ROOT = ROOT / "Environment/Modular"
MODULAR_BASE = "buildings/kenney-modular-buildings/Models/FBX format/"
MODULAR_MODELS = """building-block building-corner-bottom building-corner-top
building-corner-window-middle building-corner-window-narrow building-corner-window-sill
building-corner-window-top-round building-corner-window-top-square building-corner-window
building-corner building-door-window-narrow building-door-window building-door
building-edges-door building-sample-house-a building-sample-house-b building-sample-house-c
building-sample-tower-a building-sample-tower-b building-sample-tower-c building-sample-tower-d
building-steps-narrow-windows-round building-steps-narrow-windows building-steps-narrow
building-steps-wide building-window-awnings building-window-balcony
building-window-door-window-round building-window-door-window building-window-large-left
building-window-large-middle building-window-large-right building-window-large
building-window-left-sill building-window-left building-window-right-sill building-window-right
building-window-sill building-window-wide-sill building-window-wide building-window
building-windows-high-middle building-windows-high-top-round building-windows-high-top-square
building-windows-round building-windows-sills-round building-windows-sills
building-windows detail-ac-a detail-ac-b door-brown-glass door-brown-window door-brown
door-white-glass door-white-window door-white roof-flat-awning-a roof-flat-awning-b
roof-flat-awning-c roof-flat-border-center-corner roof-flat-border-center
roof-flat-border-corner-slanted-passage roof-flat-border-corner-slanted
roof-flat-border-corner roof-flat-border-end roof-flat-border-side roof-flat-border-straight
roof-flat-center roof-flat-corner-high roof-flat-corner roof-flat-detail-a roof-flat-detail-b
roof-flat-detail-c roof-flat-detail-d roof-flat-top roof-gable-corner roof-gable-end
roof-gable roof-slanted-corner-a roof-slanted-corner-b roof-slanted-corner-c
roof-slanted-corner-inner roof-slanted-detail roof-slanted-flat roof-slanted-window
roof-slanted window-brown-detailed window-brown-large window-brown-narrow
window-brown-round-low window-brown-round-middle window-brown-round-narrow
window-brown-round-top window-brown-round-wide window-brown-tall window-brown-wide
window-brown window-white-detailed window-white-large window-white-narrow
window-white-round-low window-white-round-middle window-white-round-narrow
window-white-round-top window-white-round-wide window-white-tall window-white-wide
window-white""".split()
for model in MODULAR_MODELS:
    FILES.append((MODULAR_BASE + model + ".fbx", MODULAR_ROOT / (model + ".fbx")))
FILES.append((MODULAR_BASE + "Textures/colormap.png", MODULAR_ROOT / "Textures/colormap.png"))
FILES.append(("buildings/kenney-modular-buildings/License.txt", MODULAR_ROOT / "KENNEY-LICENSE.txt"))

# Kenney City Kit Roads (CC0): imported road tiles and intersections.
ROAD_ROOT = ROOT / "Environment/Roads"
ROAD_BASE = "props/kenney-city-kit-roads/Models/FBX format/"
ROAD_MODELS = """road-straight road-straight-half road-crossroad road-crossroad-line
road-crossroad-path road-bend road-bend-square road-curve road-intersection
road-intersection-line road-intersection-path road-side road-square
road-roundabout road-side-entry road-side-exit road-end""".split()
for model in ROAD_MODELS:
    FILES.append((ROAD_BASE + model + ".fbx", ROAD_ROOT / (model + ".fbx")))
FILES.append((ROAD_BASE + "Textures/colormap.png", ROAD_ROOT / "Textures/colormap.png"))
FILES.append(("props/kenney-city-kit-roads/License.txt", ROAD_ROOT / "KENNEY-LICENSE.txt"))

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

# Kenney UI Pack (CC0): compact menu/button/panel sprites.
UI_ZIP = Path("/tmp/kenney-ui-pack.zip")
UI_URL = "https://raw.githubusercontent.com/bill2432/kenney-2d-mirror/main/packs/ui-pack.zip"
with urlopen(UI_URL, timeout=60) as response:
    UI_ZIP.write_bytes(response.read())
ui_root = ROOT / "Art/UI/Kenney"
ui_root.mkdir(parents=True, exist_ok=True)
with ZipFile(UI_ZIP) as archive:
    pngs = [name for name in archive.namelist() if name.lower().endswith(".png") and not name.endswith("/")]
    for name in pngs:
        # Keep the pack's actual PNG sprite files; ignore previews and metadata.
        leaf = Path(name).name
        if not leaf or leaf.startswith("."):
            continue
        destination = ui_root / leaf
        if not destination.exists():
            destination.write_bytes(archive.read(name))
    print(f"Extracted {len(pngs)} Kenney UI PNG sprites.")

# Grab3D Man Base Mesh (CC0): realistic rigged male with included walk/run clips.
# The FBX is used as the actual player source; the existing Quaternius models remain NPC fallbacks.
CHARACTER_DIR = ROOT / "Characters/Source"
CHARACTER_DIR.mkdir(parents=True, exist_ok=True)
CHARACTER_FBX = CHARACTER_DIR / "man-base-character-rigged.fbx"
if not CHARACTER_FBX.exists() or CHARACTER_FBX.stat().st_size < 1000000:
    CHARACTER_URL = "https://grab3d.com/dl/man-base-character-rigged/man-base-character-rigged.fbx"
    try:
        with urlopen(CHARACTER_URL, timeout=90) as response:
            character_data = response.read()
        if len(character_data) < 1000000 or not character_data.startswith(b"Kaydara FBX"):
            raise RuntimeError("download did not return a valid FBX file")
        CHARACTER_FBX.write_bytes(character_data)
        print(f"Downloaded realistic rigged CC0 player ({len(character_data)} bytes).")
    except Exception as exc:
        raise SystemExit(f"Realistic rigged player download failed: {CHARACTER_URL}: {exc}")
(CHARACTER_DIR / "GRAB3D-CC0-LICENSE.txt").write_text(
    "Man Base Mesh by Grab3D. CC0 1.0 public domain dedication.\n"
    "Source: https://grab3d.com/models/characters/man-base-character/\n"
    "Rigged version includes walk and run animation takes.\n",
    encoding="utf-8"
)

print(f"Prepared {len(FILES)} CC0 3D/PBR files plus Kenney UI sprites.")
