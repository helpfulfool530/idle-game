#!/usr/bin/env python3
"""Downloads the scenery kit listed in assets.json into Assets/External/<id>/.

    python3 Tools/art/fetch.py              everything that is not there yet
    python3 Tools/art/fetch.py fern_02      only these ids
    python3 Tools/art/fetch.py --list       what there is to fetch, without going online

All of it is CC0, from Poly Haven (polyhaven.com) and ambientCG (ambientcg.com). Needs Python 3 and Pillow.
What has "asked": true is only fetched by its name, and lies outside Assets: the bones and muscles for Tools/art/arms.

Whatever the site calls its files, they end up with the same names here:
    <id>.fbx                                    a model
    <id>.gltf and <id>.bin                      a model with "format": "gltf"; Unity cannot open these by itself
    <id>[_<set>]_diff_<size>.jpg                color; .png with the cut-out in its alpha where there is one
    <id>[_<set>]_nor_gl_<size>.jpg              normals, OpenGL form (green is up), which is what Unity wants
    <id>[_<set>]_arm_<size>.jpg                 red ambient occlusion, green roughness, blue metal
<set> is there when a model has more than one set of textures, such as "bark" and "twig".
"""
import hashlib
import io
import json
import re
import sys
import time
import urllib.error
import urllib.request
import zipfile
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
OUT = HERE.parent.parent / "Assets" / "External"
AGENT = {"User-Agent": "scenery-fetch/1.0"}
STAMP = ".fetched.json"                 # Unity does not look at names that begin with a dot
RECIPE = 1                              # raise this when the files are made differently, to make them all again
MAP = re.compile(r"^(?:(.+)_)?(diffuse|diff|nor_gl|arm|alpha|opacity)$", re.I)
SAME = {"diffuse": "diff", "opacity": "alpha"}


def get(url, size=None, md5=None):
    """The bytes behind a link, tried up to four times and checked against what the site says about them."""
    for turn in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=120) as answer:
                data = answer.read()
            if size and len(data) != size:
                raise OSError(f"{len(data)} bytes instead of {size}")
            if md5 and hashlib.md5(data).hexdigest() != md5:
                raise OSError("the md5 does not match")
            return data
        except (OSError, urllib.error.URLError) as wrong:
            if turn == 3 or getattr(wrong, "code", 0) in (400, 403, 404):
                raise SystemExit(f"{url}: {wrong}")
            time.sleep(2 ** (turn + 1))


def polyhaven(asset, name):
    """Returns {file name: bytes} for one Poly Haven asset."""
    size = asset["size"]
    listing = json.loads(get(f"https://api.polyhaven.com/files/{asset['id']}"))
    made, sets = {}, {}
    if asset["kind"] == "model":
        form = asset.get("format", "fbx")
        model = listing[form][size][form]
        made[f"{name}.{form}"] = get(model["url"], model["size"], model["md5"])
        if form == "gltf":                         # the shapes are in a file of their own
            for path, file in model["include"].items():
                if path.endswith(".bin"):
                    made[Path(path).name] = get(file["url"], file["size"], file["md5"])
    for key, sizes in listing.items():
        found = MAP.match(key)
        if found and size in sizes:
            kind = found[2].lower()
            sets.setdefault((found[1] or "").lower(), {})[SAME.get(kind, kind)] = sizes[size]
    for part, maps in sorted(sets.items()):
        if "diff" not in maps:
            continue
        if len(maps) == 1 and "alpha" in sets.get("", {}):
            maps["alpha"] = sets[""]["alpha"]      # a second color for the same leaves, such as "dry"
        pictures = {}
        for kind, forms in maps.items():
            file = forms.get("png" if kind == "alpha" else "jpg") or forms.get("png") or forms.get("jpg")
            if file:
                pictures[kind] = get(file["url"], file["size"], file["md5"])
        made.update(textures(f"{name}_{part}" if part else name, size, pictures))
    return made


def ambientcg(asset, name):
    """The same for ambientCG, which gives one zip with the maps apart. It has no hashes, only the size of the zip."""
    size = asset["size"]
    about = json.loads(get(f"https://ambientcg.com/api/v2/full_json?id={asset['id']}&include=downloadData"))
    files = about["foundAssets"][0]["downloadFolders"]["default"]["downloadFiletypeCategories"]["zip"]["downloads"]
    file = next(f for f in files if f["attribute"] == f"{size.upper()}-JPG")
    pack = zipfile.ZipFile(io.BytesIO(get(file["downloadLink"], file["size"])))

    def part(kind):
        inside = [n for n in pack.namelist() if n.endswith(f"_{kind}.jpg")]
        return pack.read(inside[0]) if inside else None

    pictures = {"diff": part("Color"), "nor_gl": part("NormalGL"), "alpha": part("Opacity")}
    rough, occlusion, metal = part("Roughness"), part("AmbientOcclusion"), part("Metalness")
    if rough:
        green = Image.open(io.BytesIO(rough)).convert("L")
        red = Image.open(io.BytesIO(occlusion)).convert("L") if occlusion else Image.new("L", green.size, 255)
        blue = Image.open(io.BytesIO(metal)).convert("L") if metal else Image.new("L", green.size, 0)
        pictures["arm"] = save(Image.merge("RGB", (red, green, blue)), "JPEG")
    return textures(name, size, {k: v for k, v in pictures.items() if v})


def whole(asset):
    """One archive, kept as it is, and known by its sha256."""
    file = OUT.parent.parent / asset["into"]
    if file.exists() and hashlib.sha256(file.read_bytes()).hexdigest() == asset["sha256"]:
        return "there"
    data = get(asset["file"], asset["bytes"])
    if hashlib.sha256(data).hexdigest() != asset["sha256"]:
        raise SystemExit(f"{asset['file']}: not the file that it was")
    file.parent.mkdir(parents=True, exist_ok=True)
    file.write_bytes(data)
    return "fetched"


def textures(name, size, pictures):
    """Names one set of maps, and puts the cut-out into the color's alpha, where URP looks for it."""
    made = {f"{name}_{kind}_{size}{ending(data)}": data
            for kind, data in pictures.items() if kind in ("nor_gl", "arm")}
    color = pictures["diff"]
    if "alpha" in pictures:
        picture = Image.open(io.BytesIO(color)).convert("RGB")
        cut = Image.open(io.BytesIO(pictures["alpha"]))
        # An 8-bit "L" copy of a 16-bit picture would be cut off at 255, so bring it down first.
        cut = cut.point(lambda v: v / 257).convert("L") if cut.mode.startswith("I") else cut.convert("L")
        if cut.getextrema()[0] < 255:
            picture.putalpha(cut.resize(picture.size) if cut.size != picture.size else cut)
            color = save(picture, "PNG")
    made[f"{name}_diff_{size}{ending(color)}"] = color
    return made


def ending(data):
    return ".png" if data[:4] == b"\x89PNG" else ".jpg"


def save(picture, form):
    out = io.BytesIO()
    picture.save(out, form, **({"quality": 95, "subsampling": 0} if form == "JPEG" else {"compress_level": 6}))
    return out.getvalue()


def ready(folder, wanted):
    """True when the folder holds just what this entry of the manifest gave the last time."""
    try:
        stamp = json.loads((folder / STAMP).read_text())
        return stamp["from"] == wanted and all(
            (folder / name).stat().st_size == size for name, size in stamp["files"].items())
    except (OSError, ValueError, KeyError):
        return False


def stamped(folder):
    """The names of the files that this script put there before."""
    try:
        return set(json.loads((folder / STAMP).read_text())["files"])
    except (OSError, ValueError, KeyError):
        return set()


def main():
    assets = json.loads((HERE / "assets.json").read_text())["assets"]
    asked = [a for a in sys.argv[1:] if not a.startswith("-")]
    unknown = set(asked) - {a["id"] for a in assets}
    if unknown:
        raise SystemExit("not in assets.json: " + ", ".join(sorted(unknown)))
    for asset in assets:
        name = asset["id"]
        if asked and name not in asked or not asked and asset.get("asked") and "--list" not in sys.argv:
            continue
        count = f"{asset['triangles']:,} triangles" if "triangles" in asset else asset["kind"]
        if "--list" in sys.argv:
            print(f"{name:24} {asset['size']}  {count:22} {asset['for']}")
            continue
        if asset["source"] == "lifesciencedb":
            print(f"{name:24} {whole(asset)}")
            continue
        folder = OUT / name
        wanted = {k: asset[k] for k in ("id", "source", "kind", "size", "format") if k in asset} | {"recipe": RECIPE}
        state = "there"
        if not ready(folder, wanted):
            files = {"polyhaven": polyhaven, "ambientcg": ambientcg}[asset["source"]](asset, name)
            folder.mkdir(parents=True, exist_ok=True)
            for file, data in files.items():
                part = folder / f".{file}.part"
                part.write_bytes(data)
                part.replace(folder / file)
            for old in stamped(folder) - set(files):
                (folder / old).unlink(missing_ok=True)
            sizes = {file: len(data) for file, data in sorted(files.items())}
            (folder / STAMP).write_text(json.dumps({"from": wanted, "files": sizes}, indent=1))
            state = "fetched"
        sizes = json.loads((folder / STAMP).read_text())["files"]
        print(f"{name:24} {state:8} {len(sizes):2} files {sum(sizes.values()) / 1e6:7.1f} MB  {count}", flush=True)
    print("Models and textures from Poly Haven (polyhaven.com) and ambientCG (ambientcg.com), all CC0.")


if __name__ == "__main__":
    main()
