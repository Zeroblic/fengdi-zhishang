using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fief
{
    // Static textured meshes, not camera-facing billboards. Each ID owns just one
    // runtime mesh/material pair; the sample scene owns the instances and textures.
    internal sealed class TripoKit : IDisposable
    {
        sealed class Model
        {
            public Mesh mesh;
            public Material[] materials;
            public Vector3[] points;
            public readonly Dictionary<float,Bounds> frames = new();

            // Reservoir of measured frames, not rotated local AABBs. Recalling
            // a worker or changing season should not scan 100k vertices again.
            public Bounds Frame(float angle)
            {
                if(frames.TryGetValue(angle,out var cached)) return cached;
                var turn=Quaternion.Euler(0,angle,0);
                var low=turn*points[0];
                var high=low;
                foreach(var p in points)
                {
                    var q=turn*p;
                    low=Vector3.Min(low,q);
                    high=Vector3.Max(high,q);
                }
                var result=new Bounds((low+high)*.5f,high-low);
                frames.Add(angle,result);
                return result;
            }
        }

        readonly Dictionary<string, Model> models = new();
        readonly Shader shader;
        Material lining;
        bool disposed;

        public TripoKit(Shader shader)
        {
            if (!shader) throw new ArgumentNullException(nameof(shader));
            this.shader = shader;
        }

        Material Surface(string name, Texture2D albedo, Color tint) =>
            new Material(shader)
            {
                name = name, mainTexture = albedo, color = tint,
                enableInstancing = true, hideFlags = HideFlags.DontSave
            };

        static int[] ReadIndices(BinaryReader reader, int count, int vertices, bool wide)
        {
            var result = new int[count];
            for (int i = 0; i < count; i++)
            {
                int index = wide ? reader.ReadInt32() : reader.ReadUInt16();
                if ((uint)index >= (uint)vertices) throw new InvalidDataException("Invalid Tripo index");
                result[i] = index;
            }
            return result;
        }

        internal static Mesh ReadMesh(TextAsset file, string name, out Vector3[] points)
        {
            // Tools/Tripo3D: both formats have an 8-float vertex. F3D1 (convert.py)
            // uses 16-bit indices and F3D2 (fine.py) keeps 32-bit high-detail meshes.
            if (!file) throw new InvalidDataException("Missing Manor3D mesh: " + name);
            using var stream = new MemoryStream(file.bytes, false);
            using var reader = new BinaryReader(stream);
            uint magic = reader.ReadUInt32();
            bool wide = magic == 0x32443346u;
            if (!wide && magic != 0x31443346u) throw new InvalidDataException("Bad F3D format: " + name);
            int n = reader.ReadInt32(), body = reader.ReadInt32(), inset = reader.ReadInt32();
            if (n <= 0 || (!wide && n > 65535) || body <= 0 || inset < 0 || body % 3 != 0 || inset % 3 != 0 ||
                stream.Length != 16L + 32L*n + (wide ? 4L : 2L)*((long)body + inset))
                throw new InvalidDataException("Bad F3D counts: " + name);

            points = new Vector3[n];
            var normals = new Vector3[n];
            var uv = new Vector2[n];
            var colors = new Color32[n];
            for (int i = 0; i < n; i++)
            {
                points[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                colors[i] = new Color32(255, 255, 255, 255);
            }
            var triangles = ReadIndices(reader, body, n, wide);
            var backing = ReadIndices(reader, inset, n, wide);
            var mesh = new Mesh
            {
                name = name, hideFlags = HideFlags.DontSave,
                indexFormat = wide ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16,
                vertices = points, normals = normals, uv = uv, colors32 = colors,
                subMeshCount = inset == 0 ? 1 : 2
            };
            mesh.SetTriangles(triangles, 0, false);
            if (inset != 0) mesh.SetTriangles(backing, 1, false);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        Model Load(string id)
        {
            var texture = ManorAssets.Get<Texture2D>(id.StartsWith("Rock", StringComparison.Ordinal) ? "RockColor" : id + "_Color");
            if (!texture) throw new InvalidDataException("Missing Manor3D texture: " + id);
            var mesh = ReadMesh(ManorAssets.Get<TextAsset>(id), "Tripo " + id, out var points);
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            texture.wrapMode = TextureWrapMode.Clamp;
            var materials = new Material[mesh.subMeshCount];
            materials[0] = Surface("Tripo " + id, texture, Color.white);
            if (mesh.subMeshCount == 2)
            {
                if (!lining)
                    lining = Surface("Interior timber", Texture2D.whiteTexture, new Color(.15f, .105f, .075f));
                materials[1] = lining;
            }
            var result = new Model { mesh = mesh, materials = materials, points = points };
            models.Add(id, result);
            return result;
        }

        // Geometry lives in the same frame as Place, even for a rotated hold.
        public (Mesh mesh,Material material) Shared(string id)
        {
            if(!models.TryGetValue(id,out var m)) m=Load(id);
            return (m.mesh,m.materials[0]);
        }

        public Vector3 Summit(string id)
        {
            var points=models[id].points;
            var peak=points[0];
            foreach(var p in points) if(p.y>peak.y) peak=p;
            return peak;
        }

        // Inputs are in world space; use an unscaled or uniformly scaled scene root.
        // The baked orientation already has a centred pivot at ground height, X span 1.
        public GameObject Place(Transform parent, string id, Vector3 basePosition, float width, float extraYaw = 0f)
        {
            if (disposed) throw new ObjectDisposedException(nameof(TripoKit));
            if (!(width > 0f)) throw new ArgumentOutOfRangeException(nameof(width));
            if (!models.TryGetValue(id, out var model)) model = Load(id);
            Quaternion turn = Quaternion.Euler(0f, extraYaw, 0f);
            float scale = width;
            if (extraYaw != 0f)
            {
                var frame=model.Frame(extraYaw);
                scale=width/frame.size.x;
                basePosition-=new Vector3(frame.center.x,0,frame.center.z)*scale;
            }
            var instance = new GameObject("Tripo " + id);
            var tr = instance.transform;
            tr.SetPositionAndRotation(basePosition, turn);
            tr.localScale = Vector3.one * scale;
            if (parent)
            {
                tr.SetParent(parent, true);
                instance.layer = parent.gameObject.layer;
            }
            instance.AddComponent<MeshFilter>().sharedMesh = model.mesh;
            instance.AddComponent<MeshRenderer>().sharedMaterials = model.materials;
            return instance;
        }

        // Review only: independently verify the world-space silhouette after
        // parenting. The centre of a rotated Unity MeshRenderer can be offset.
        public Vector3 WorldCentre(string id,Transform instance)
        {
            var points=models[id].points;
            var matrix=instance.localToWorldMatrix;
            var low=matrix.MultiplyPoint3x4(points[0]);
            var high=low;
            foreach(var point in points)
            {
                var world=matrix.MultiplyPoint3x4(point);
                low=Vector3.Min(low,world);
                high=Vector3.Max(high,world);
            }
            return (low+high)*.5f;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var model in models.Values)
            {
                Object.Destroy(model.mesh);
                Object.Destroy(model.materials[0]);
            }
            models.Clear();
            if (lining) Object.Destroy(lining);
        }
    }
}

