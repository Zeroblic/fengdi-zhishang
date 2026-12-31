"""Convert the twelve recorded Manor GLBs, offline. Python 3.10+, no packages.

Pass the V0.1 Raw directory, with its sibling Work directory, from the repo root.
Assets are emitted into this copy of the Unity project, not the source archive.
The companion _Color.jpg files are the original glTF image byte streams; Unity
imports those as sRGB textures and builds the mip chains at asset import time.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
import struct


OUT = Path(__file__).resolve().parents[2] / "Assets/Manor3D/Art/Tripo"
IDS = set("B01 B02 B03 B04 B05 B06 O01 O02 L01 L02 L03 L04".split())
HEADER = struct.Struct("<4sIII")   # magic/version, vertex count, opaque and lining index counts
VERTEX = struct.Struct("<8f")      # position.xyz, normal.xyz, uv.xy


def sha(data):
    return hashlib.sha256(data).hexdigest().upper()


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read_glb(data):
    """Strict subset used by the recorded assets: one untransformed triangle primitive."""
    magic, version, size, count, kind = struct.unpack_from("<4sIII4s", data)
    require((magic, version, size, kind) == (b"glTF", 2, len(data), b"JSON"), "invalid GLB")
    doc = json.loads(data[20:20+count])
    length, kind = struct.unpack_from("<I4s", data, 20+count)
    blob = memoryview(data)[28+count:]
    require(kind == b"BIN\0" and len(blob) == length, "expected embedded BIN")
    node, = doc["nodes"]
    require(node.get("mesh") == 0 and set(node) <= {"name", "mesh"}, "unexpected transform")
    mesh, = doc["meshes"]
    primitive, = mesh["primitives"]
    require(primitive.get("mode", 4) == 4 and primitive["material"] == 0, "unsupported primitive")
    material, = doc["materials"]
    pbr = material["pbrMetallicRoughness"]
    require(pbr.get("baseColorFactor", [1]*4) == [1]*4 and
            pbr["baseColorTexture"]["index"] == 0 and doc["textures"][0]["source"] == 0,
            "unexpected base color")

    def view(index):
        v = doc["bufferViews"][index]
        require(v["buffer"] == 0 and "byteStride" not in v, "expected packed buffer")
        start = v.get("byteOffset", 0)
        return blob[start:start+v["byteLength"]]

    def attr(index, shape):
        a = doc["accessors"][index]
        require(a["type"] == shape and "sparse" not in a and not a.get("normalized"), "unexpected accessor")
        fmt = {"VEC3": {5126: "3f"}, "VEC2": {5126: "2f"}, "SCALAR": {5123: "H", 5125: "I"}}
        record = struct.Struct("<" + fmt[shape][a["componentType"]])
        start = a.get("byteOffset", 0)
        values = view(a["bufferView"])[start:start+record.size*a["count"]]
        require(len(values) == record.size*a["count"], "truncated buffer")
        return list(record.iter_unpack(values))

    vi = primitive["attributes"]
    pos = attr(vi["POSITION"], "VEC3")
    normals = attr(vi["NORMAL"], "VEC3")
    uv = attr(vi["TEXCOORD_0"], "VEC2")
    indices = [i for (i,) in attr(primitive["indices"], "SCALAR")]
    require(len(pos) == len(normals) == len(uv) and max(indices) < len(pos), "bad vertex range")
    image, = doc["images"]
    require(image["mimeType"] == "image/jpeg", "expected JPEG")
    return pos, normals, uv, indices, bytes(view(image["bufferView"]))


def lining(code):
    # Same inset occluders as the earlier Tripo turntable's Interior pass.
    # Keep them separate from the textured source triangles for a dark matte material.
    if code == "B05":
        return [(-.475, -.162, .126), (.452, -.162, .126), (.452, .028, .126),
                (-.475, .028, .126)], (0, 0, 1), [0, 1, 2, 0, 2, 3]
    if code == "O01":
        disk = [(0, -.285, 0)]
        faces = []
        for i in range(24):
            a = i*math.tau/24
            disk.append((.358*math.cos(a), -.285, .358*math.sin(a)))
            faces.extend((0, (i+1) % 24 + 1, i+1))
        return disk, (0, 1, 0), faces
    if code in ("B01", "B02"):
        x, z, y = (.383, .328, -.384) if code == "B01" else (.271, .35, -.367)
        return [(-x, y, -z), (x, y, -z), (x, y, z), (-x, y, z)], (0, 1, 0), [0, 3, 2, 0, 2, 1]
    return [], (0, 1, 0), []


def bridge_heading(points):
    # The sculpt is slightly curved: align its longest horizontal principal axis to +X.
    cx = sum(p[0] for p in points)/len(points)
    cz = sum(p[2] for p in points)/len(points)
    xx = sum((p[0]-cx)**2 for p in points)
    zz = sum((p[2]-cz)**2 for p in points)
    xz = sum((p[0]-cx)*(p[2]-cz) for p in points)
    return (-.5*math.degrees(math.atan2(2*xz, xx-zz))) % 360


def convert(raw, record):
    name = record["name"]
    code = name[:3]
    source = (raw / name / "v01" / (name + ".glb")).read_bytes()
    require(sha(source) == record["glbSha256"], name + ": GLB SHA-256 differs from ledger")
    pos, norm, uv, idx, jpg = read_glb(source)
    require(sha(jpg) == record["textures"][0]["sha256"], name + ": JPEG SHA-256 differs from ledger")
    nv, ni = len(pos), len(idx)
    require(nv == record["vertices"] and ni == 3*record["triangles"], name + ": bad counts")
    head = bridge_heading(pos) if code == "L01" else record["heading"]
    floor, normal, faces = lining(code)
    pos.extend(floor)
    norm.extend([normal]*len(floor))
    uv.extend([(0, 0)]*len(floor))
    idx.extend(nv+i for i in faces)

    # Old camera travels from +Z toward +X. Unity camera looks north from -Z.
    # Project onto screen right and negate the former eye axis (handedness flip).
    angle = math.radians(head)
    c, s = math.cos(angle), math.sin(angle)

    def orient(x, y, z):
        return (c*x-s*z, y, -s*x-c*z)

    points = [orient(*p) for p in pos]
    low = [min(axis) for axis in zip(*points)]
    high = [max(axis) for axis in zip(*points)]
    w, h, d = [b-a for a, b in zip(low, high)]
    cx, cz = low[0]+w/2, low[2]+d/2
    require(w > 0 and len(pos) < 65536, "invalid width or too many vertices")
    result = bytearray(HEADER.pack(b"F3D1", len(pos), ni, len(faces)))
    fallback = 0
    for (x, y, z), normal, (u, v) in zip(points, norm, uv, strict=True):
        nx, ny, nz = orient(*normal)
        ln = math.hypot(nx, ny, nz)
        if ln < 1e-6:  # two zero normals on B05; same fallback as the turntable
            nx, ny, nz, ln = 0., 1., 0., 1.
            fallback += 1
        result += VERTEX.pack((x-cx)/w, (y-low[1])/w, (z-cz)/w, nx/ln, ny/ln, nz/ln, u, 1-v)
    for i in range(0, len(idx), 3):
        result += struct.pack("<3H", idx[i], idx[i+2], idx[i+1])
    print(f"{name}: {nv} verts {ni//3} triangles + {len(faces)//3} lining; "
          f"heading {head:.4f}; W/H/D 1.0000/{h/w:.4f}/{d/w:.4f}; up fallback {fallback}")
    print(f"  GLB {sha(source)} JPEG {sha(jpg)} mesh {sha(result)}")
    return {code + ".bytes": result, code + "_Color.jpg": jpg}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("raw", type=Path)
    parser.add_argument("--out", type=Path, default=OUT, help="Tripo output folder")
    parser.add_argument("--check", action="store_true", help="verify existing assets without writing")
    args = parser.parse_args()
    ledger = args.raw.parent / "Work" / "渲染台账.json"
    records = json.loads(ledger.read_text(encoding="utf-8-sig"))
    require(len(records) == len(IDS) and {r["name"][:3] for r in records} == IDS, "unexpected asset list")
    print("Ledger SHA256", sha(ledger.read_bytes()))
    assets = {}
    for record in records:
        assets.update(convert(args.raw, record))
    if not args.check:
        args.out.mkdir(parents=True, exist_ok=True)
        for name, data in assets.items():
            (args.out / name).write_bytes(data)
    for name, data in assets.items():
        require((args.out / name).read_bytes() == data, "asset mismatch: " + name)
    print(f"Verified {len(records)} sources and {len(assets)} files, {sum(map(len, assets.values()))} bytes")


if __name__ == "__main__":
    main()

