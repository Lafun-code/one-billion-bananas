using System.Collections.Generic;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Builds the incline belt that carries a line over the pit rim, from the factory pack's straight belt
    /// (no separate model file: the pack's license forbids redistributing derived meshes, so it is made at runtime).
    /// Two copies of the straight piece are laid end to end (the second stretched for the overhang) and the frame is
    /// sheared up along the run; legs stay vertical and stretch down to the ground; the running strip keeps its
    /// <c>run</c> blend shape, so the shared <see cref="BeltVisual"/> clip still animates it.
    /// Local frame: +Z = travel, origin = centre of the first cell, ground at y = 0, rise starts at z = −0.5.
    /// </summary>
    public static class BeltRamp
    {
        /// <summary>Top of the legs / underside of the frame in the pack's straight piece.</summary>
        private const float FrameBottom = 0.35f;

        private static readonly Dictionary<(Mesh, float, float), Mesh> Cache = new Dictionary<(Mesh, float, float), Mesh>();

        /// <summary>
        /// Instantiates <paramref name="straightPrefab"/> and swaps its meshes for the incline:
        /// <paramref name="slope"/> = rise per metre, <paramref name="secondLength"/> = run of the second copy (cells).
        /// </summary>
        public static GameObject Create(GameObject straightPrefab, float slope, float secondLength, Transform parent)
        {
            var go = Object.Instantiate(straightPrefab, parent);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.sharedMesh.isReadable) mf.sharedMesh = Get(mf.sharedMesh, slope, secondLength);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                smr.sharedMesh = Get(smr.sharedMesh, slope, secondLength);
                smr.localBounds = smr.sharedMesh.bounds;
                smr.updateWhenOffscreen = false;
            }
            return go;
        }

        /// <summary>Height added at run <paramref name="u"/> (metres from the ramp's back edge).</summary>
        public static float Rise(float slope, float u) => slope * Mathf.Max(0f, u);

        private static Mesh Get(Mesh src, float slope, float second)
        {
            var key = (src, slope, second);
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = Build(src, slope, second);
            Cache[key] = m;
            return m;
        }

        /// <summary>Maps a source vertex of copy <paramref name="copy"/> into the ramp.</summary>
        private static Vector3 Map(Vector3 v, int copy, float slope, float second)
        {
            // Run (metres from the ramp's back edge) and the stretch of this copy.
            float s = copy == 0 ? 1f : second;
            float u = copy == 0 ? v.z + 0.5f : 1f + (v.z + 0.5f) * s;
            float rise = Rise(slope, u);
            float y = v.y >= FrameBottom ? v.y + rise : v.y * (FrameBottom + rise) / FrameBottom; // legs reach the ground
            return new Vector3(v.x, y, u - 0.5f);
        }

        private static Vector3 MapNormal(Vector3 n, int copy, float slope, float second)
        {
            // Inverse transpose of the frame's shear (y' = y + slope·z', z' = s·z).
            float s = copy == 0 ? 1f : second;
            var r = new Vector3(n.x, n.y, -slope * n.y + n.z / s);
            return r.sqrMagnitude > 1e-12f ? r.normalized : n;
        }

        private static Mesh Build(Mesh src, float slope, float second)
        {
            var sv = src.vertices;
            var sn = src.normals;
            var st = src.tangents;
            int n = sv.Length;
            var v = new Vector3[n * 2];
            var nn = sn != null && sn.Length == n ? new Vector3[n * 2] : null;
            var tt = st != null && st.Length == n ? new Vector4[n * 2] : null;
            for (int c = 0; c < 2; c++)
                for (int i = 0; i < n; i++)
                {
                    v[c * n + i] = Map(sv[i], c, slope, second);
                    if (nn != null) nn[c * n + i] = MapNormal(sn[i], c, slope, second);
                    if (tt != null) tt[c * n + i] = st[i];
                }

            var mesh = new Mesh { name = src.name + "_Ramp" };
            if (n * 2 > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = v;
            if (nn != null) mesh.normals = nn;
            if (tt != null) mesh.tangents = tt;
            for (int ch = 0; ch < 8; ch++)
            {
                var uvs = new List<Vector4>();
                src.GetUVs(ch, uvs);
                if (uvs.Count != n) continue;
                uvs.AddRange(new List<Vector4>(uvs));
                mesh.SetUVs(ch, uvs);
            }
            var cols = src.colors;
            if (cols != null && cols.Length == n)
            {
                var cc = new Color[n * 2];
                cols.CopyTo(cc, 0);
                cols.CopyTo(cc, n);
                mesh.colors = cc;
            }

            mesh.subMeshCount = src.subMeshCount;
            for (int sm = 0; sm < src.subMeshCount; sm++)
            {
                var tri = src.GetTriangles(sm);
                var t2 = new int[tri.Length * 2];
                for (int i = 0; i < tri.Length; i++)
                {
                    t2[i] = tri[i];
                    t2[tri.Length + i] = tri[i] + n;
                }
                mesh.SetTriangles(t2, sm);
            }

            // Blend shapes (the belt strip's "run"): map base + delta, keep the difference.
            var dv = new Vector3[n];
            var dn = new Vector3[n];
            var dt = new Vector3[n];
            for (int b = 0; b < src.blendShapeCount; b++)
            {
                string name = src.GetBlendShapeName(b);
                for (int f = 0; f < src.GetBlendShapeFrameCount(b); f++)
                {
                    src.GetBlendShapeFrameVertices(b, f, dv, dn, dt);
                    var v2 = new Vector3[n * 2];
                    var n2 = new Vector3[n * 2];
                    var t2 = new Vector3[n * 2];
                    for (int c = 0; c < 2; c++)
                        for (int i = 0; i < n; i++)
                        {
                            v2[c * n + i] = Map(sv[i] + dv[i], c, slope, second) - Map(sv[i], c, slope, second);
                            n2[c * n + i] = dn[i];
                            t2[c * n + i] = dt[i];
                        }
                    mesh.AddBlendShapeFrame(name, src.GetBlendShapeFrameWeight(b, f), v2, n2, t2);
                }
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
