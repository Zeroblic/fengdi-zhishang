"""Pack three M08 stones for the sample scene. Offline, Python 3.10+.

Input: the repository's original rock_moss_set_01_1k.gltf, with its .bin
and textures/ directory. Source: Kless Gyzen, CC0-1.0, Poly Haven
https://polyhaven.com/a/rock_moss_set_01 . Hashes from 素材台账.json (M08).
"""
import argparse
from hashlib import sha256
import json
import math
from pathlib import Path
import struct

from convert import HEADER, VERTEX, require


OUT = Path(__file__).resolve().parents[2] / "Assets/Manor3D/Art/Rocks"
ROCKS = (3, 4, 6)  # round, tall, elongated; one-based source names


def original(path, expected):
    data = path.read_bytes()
    require(sha256(data).hexdigest() == expected, f"M08 source mismatch: {path}")
    print(f"{path.name}: {expected}")
    return data


def pack(doc, blob, number):
    # The six glTF nodes have translations for the catalogue layout only.
    # Work directly in mesh space; the pinned M08 buffers are tightly packed.
    node = next(n for n in doc["nodes"] if n["name"] == f"rock_moss_set_01_rock{number:02d}")
    primitive, = doc["meshes"][node["mesh"]]["primitives"]

    def values(accessor):
        a = doc["accessors"][accessor]
        v = doc["bufferViews"][a["bufferView"]]
        record = struct.Struct({("VEC3", 5126): "<3f", ("VEC2", 5126): "<2f",
                                ("SCALAR", 5123): "<H"}[a["type"], a["componentType"]])
        start = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        return list(record.iter_unpack(blob[start:start + a["count"] * record.size]))

    attr = primitive["attributes"]
    xyz = values(attr["POSITION"])
    normals = values(attr["NORMAL"])
    uv = values(attr["TEXCOORD_0"])
    indices = [i for i, in values(primitive["indices"])]
    require(max(indices) < len(xyz) <= 65535 and len(indices) % 3 == 0, "invalid triangles")
    lo = [min(axis) for axis in zip(*xyz)]
    hi = [max(axis) for axis in zip(*xyz)]
    w, h, d = [b - a for a, b in zip(lo, hi)]
    cx, cz = lo[0] + w / 2, lo[2] + d / 2
    output = bytearray(HEADER.pack(b"F3D1", len(xyz), len(indices), 0))
    for (x, y, z), (nx, ny, nz), (u, v) in zip(xyz, normals, uv, strict=True):
        # Match convert.py: reflect Z, invert V, reverse triangle winding.
        length = math.hypot(nx, ny, nz)
        output += VERTEX.pack((x - cx) / w, (y - lo[1]) / w, (cz - z) / w,
                              nx / length, ny / length, -nz / length, u, 1 - v)
    for a, b, c in zip(*[iter(indices)] * 3, strict=True):
        output += struct.pack("<3H", a, c, b)
    print(f"{node['name']}: {len(xyz)} vertices, {len(indices)//3} triangles, "
          f"W/H/D 1.0000/{h/w:.4f}/{d/w:.4f}")
    return output


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("gltf", type=Path)
    parser.add_argument("--out", type=Path, default=OUT)
    parser.add_argument("--check", action="store_true", help="compare without writing")
    args = parser.parse_args()
    doc = json.loads(original(args.gltf, "c36675aca9c6b2be7785c2534cf413b03ec82a5a2a5407a2b1c0cdb0346c9727"))
    folder = args.gltf.parent
    blob = original(folder / doc["buffers"][0]["uri"],
                    "de8360e6175879aaf02c171911069cf5f1852547f9ca7f10e440085dbcc3315e")
    color = doc["materials"][0]["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    image = doc["images"][doc["textures"][color]["source"]]
    jpeg = original(folder / image["uri"],
                    "40cea65d8aa4ee73a93b04af19963834d061eee9779c3fc2c1cba76eef812ccc")
    assets = {f"Rock{i}.bytes": pack(doc, blob, n) for i, n in enumerate(ROCKS)}
    assets["RockColor.jpg"] = jpeg
    if not args.check:
        args.out.mkdir(parents=True, exist_ok=True)
    for name, data in assets.items():
        path = args.out / name
        if not args.check and not path.exists():
            with path.open("xb") as out:
                out.write(data)
        require(path.read_bytes() == data, f"Output differs; use a fresh folder: {path}")
        print(f"Verified {name}: {len(data)} bytes, SHA256 {sha256(data).hexdigest()}")


if __name__ == "__main__":
    main()
