"""Offline static GLB -> F3D2 and an untouched embedded albedo. Requires NumPy and Pillow.

    python fine.py path/to/D01.glb D01 --yaw 0 --out Assets/Manor3D/Art/Fine

Like convert.py, yaw is the old turntable's camera azimuth from +Z towards +X.
F3D2 has the same little-endian header and vertex records as F3D1, but 32-bit
indices. There is no polygon reduction, welding, image resizing or re-encoding.
"""
import argparse
import hashlib
import io
import json
import math
from pathlib import Path
import re
import struct

import numpy as np
from PIL import Image


def require(test, reason):
    if not test:
        raise ValueError(reason)


def sha(data):
    return hashlib.sha256(data).hexdigest().upper()


def transform(node):
    """glTF local matrix in column-vector convention, with TRS or matrix nodes."""
    if "matrix" in node:
        return np.array(node["matrix"], dtype=float).reshape(4, 4).T
    x, y, z, w = node.get("rotation", (0, 0, 0, 1))
    matrix = np.eye(4)
    matrix[:3, :3] = np.array([
        [1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
        [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
        [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)],
    ]) * node.get("scale", (1, 1, 1))
    matrix[:3, 3] = node.get("translation", (0, 0, 0))
    return matrix


def convert(source, yaw):
    magic, ver, size, length, chunk = struct.unpack_from("<4sIII4s", source)
    require((magic, ver, size, chunk) == (b"glTF", 2, len(source), b"JSON"), "not a GLB 2.0 file")
    doc = json.loads(source[20:20+length])
    size, chunk = struct.unpack_from("<I4s", source, 20+length)
    blob = memoryview(source)[28+length:]
    require(chunk == b"BIN\0" and len(blob) == size, "expected embedded BIN chunk")

    def view(i):
        v = doc["bufferViews"][i]
        start = v.get("byteOffset", 0)
        end = start+v["byteLength"]
        require(v["buffer"] == 0 and 0 <= start < end <= len(blob), "invalid or external buffer")
        return blob[start:end]

    def attr(i, kind):
        a = doc["accessors"][i]
        require(a["type"] == kind and "bufferView" in a and "sparse" not in a, "unsupported accessor")
        t = np.dtype({5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2", 5125: "<u4", 5126: "<f4"}[a["componentType"]])
        cols = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[kind]
        stride = doc["bufferViews"][a["bufferView"]].get("byteStride", t.itemsize*cols)
        values = np.ndarray((a["count"], cols), dtype=t, buffer=view(a["bufferView"]),
                            offset=a.get("byteOffset", 0), strides=(stride, t.itemsize))
        if kind == "SCALAR":
            require(t.kind == "u" and not a.get("normalized"), "expected unsigned indices")
            return values.reshape(-1)
        if a.get("normalized"):
            return np.maximum(-1., values.astype(float)/np.iinfo(t).max)
        return values.astype(float)

    # Identify the diffuse image from the material, not its ordering in the GLB.
    images = set()
    vertices, indices = [], []
    fallback = 0
    total = 0

    def primitive(p, world):
        nonlocal total, fallback
        require(p.get("mode", 4) == 4 and not p.get("targets"), "expected static triangles")
        mat = doc["materials"][p["material"]]["pbrMetallicRoughness"]
        require(mat.get("baseColorFactor", [1]*4) == [1]*4, "unhandled material color factor")
        info = mat["baseColorTexture"]
        require("KHR_texture_transform" not in info.get("extensions", {}), "unhandled texture transform")
        images.add(doc["textures"][info["index"]]["source"])
        vi = p["attributes"]
        pos = attr(vi["POSITION"], "VEC3")
        uv = attr(vi["TEXCOORD_" + str(info.get("texCoord", 0))], "VEC2")
        idx = attr(p["indices"], "SCALAR") if "indices" in p else np.arange(len(pos), dtype="<u4")
        require(len(pos) == len(uv) and len(idx) and idx.max() < len(pos), "invalid vertex range")
        require(total + len(pos) < 2**31, "vertex count exceeds Unity limit")
        idx = idx.astype("<u4").reshape(-1, 3)
        n = attr(vi["NORMAL"], "VEC3") if "NORMAL" in vi else np.zeros_like(pos)
        missing = np.linalg.norm(n, axis=1) < 1e-8
        if missing.any():
            # Fill only missing normals, preserving all authored seams and splits.
            fallback += int(missing.sum())
            a, b, c = pos[idx.T]
            faces = np.cross(b-a, c-a)
            smooth = np.zeros_like(pos)
            for corners in idx.T:
                np.add.at(smooth, corners, faces)
            n[missing] = smooth[missing]
            n[np.linalg.norm(n, axis=1) < 1e-12] = (0., 1., 0.)
        basis = world[:3, :3]
        pos = pos @ basis.T + world[:3, 3]
        n = n @ np.linalg.inv(basis)
        n /= np.linalg.norm(n, axis=1, keepdims=True)
        uv[:, 1] = 1-uv[:, 1]
        vertices.append(np.column_stack((pos, n, uv)))
        if np.linalg.det(basis) < 0:
            idx[:, [1, 2]] = idx[:, [2, 1]]
        indices.append(idx + total)
        total += len(pos)

    def visit(index, parent):
        node = doc["nodes"][index]
        require("skin" not in node, "expected static mesh")
        world = parent @ transform(node)
        if "mesh" in node:
            for p in doc["meshes"][node["mesh"]]["primitives"]:
                primitive(p, world)
        for child in node.get("children", []):
            visit(child, world)

    # Flip handedness for a Unity camera looking down +Z, then re-centre the base.
    angle = math.radians(yaw)
    c, s = math.cos(angle), math.sin(angle)
    orient = np.array([[c, 0, -s, 0], [0, 1, 0, 0], [-s, 0, -c, 0], [0, 0, 0, 1]])
    for root in doc["scenes"][doc.get("scene", 0)]["nodes"]:
        visit(root, orient)
    require(len(images) == 1, f"expected one shared base color, found {len(images)}")
    image = doc["images"][images.pop()]
    color = bytes(view(image["bufferView"]))
    with Image.open(io.BytesIO(color)) as header:
        ext = {"JPEG": ".jpg", "PNG": ".png"}[header.format]
        size = header.size
    v = np.concatenate(vertices)
    f = np.concatenate(indices).astype("<u4", copy=False)
    low = v[:, :3].min(axis=0)
    span = v[:, :3].max(axis=0)-low
    require(span[0] > 0 and f.size < 2**31, "invalid width or index count")
    v[:, :3] = (v[:, :3]-low-span*(.5, 0, .5))/span[0]
    v = v.astype("<f4")
    require(np.isfinite(v).all() and f.max() < len(v), "invalid mesh")
    body = struct.pack("<4sIII", b"F3D2", len(v), f.size, 0) + v.tobytes() + f.tobytes()
    print(f"yaw={yaw:g} primitives={len(vertices)} verts={len(v)} triangles={len(f)} "
          f"maxIndex={f.max()} normalFallback={fallback} W/H/D=1/{span[1]/span[0]:.5f}/{span[2]/span[0]:.5f}")
    print(f"baseColor={size[0]}x{size[1]}{ext} embeddedImages={len(doc['images'])}")
    return body, color, ext


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("id")
    parser.add_argument("--yaw", type=float, default=0.)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--check", action="store_true", help="verify outputs without writing")
    args = parser.parse_args()
    require(re.fullmatch(r"[A-Za-z][A-Za-z0-9_]*", args.id), "expected asset ID")
    data = args.source.read_bytes()
    print(f"{args.id} source={args.source.name} SHA256={sha(data)}")
    mesh, color, ext = convert(data, args.yaw)
    files = {args.id + ".bytes": mesh, args.id + "_Color" + ext: color}
    if not args.check:
        args.out.mkdir(parents=True, exist_ok=True)
        for filename, content in files.items():
            (args.out / filename).write_bytes(content)
    for filename, content in files.items():
        require((args.out / filename).read_bytes() == content, "read-back mismatch: " + filename)
        print(f"{filename} {len(content)} bytes SHA256={sha(content)}")


if __name__ == "__main__":
    main()
