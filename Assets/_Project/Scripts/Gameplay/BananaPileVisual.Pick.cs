using System.Collections.Generic;
using BillionBananas.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Crosshair picking of single pile bananas: the ray is tested against every drawn banana (shell and deep stack,
    /// each as a capsule along the mesh's long axis) near the ray, and the front-most hit is the one the player sees.
    /// The picked banana is drawn highlighted (<see cref="SetHighlight"/>) and can be taken out exactly
    /// (<see cref="TryRemovePicked"/>).
    /// </summary>
    public sealed partial class BananaPileVisual
    {
        [Header("Picking")]
        [Tooltip("Extra pick radius around a banana (×mesh thickness), so thin bananas are easy to aim at.")]
        public float PickRadiusScale = 1.35f;
        [Tooltip("Optional highlight material for the aimed banana; default: a brightened copy of BodyMaterials[0].")]
        public Material HighlightMaterial;

        /// <summary>One pile banana under the crosshair.</summary>
        public struct Pick
        {
            public Vector2Int Cell;
            public int Id;
            public Pose Pose;
            public float Distance;
            public Matrix4x4 Matrix;
            public BananaKind Kind;
        }

        private bool _hasHighlight;
        private Matrix4x4 _highlight;
        private Material _runtimeHighlight;
        private readonly List<Matrix4x4> _highlightList = new List<Matrix4x4>(1);

        /// <summary>Front-most pile banana hit by the ray within <paramref name="maxDistance"/> (world space).</summary>
        public bool TryPick(Vector3 origin, Vector3 direction, float maxDistance, out Pick pick)
        {
            pick = default;
            if (_field == null || _single || _drawScale != Vector3.one) return false;
            Vector3 dir = direction.normalized;
            Mesh mesh = BananaMesh != null ? BananaMesh : _fallbackMesh;
            Bounds mb = mesh != null ? mesh.bounds : new Bounds(Vector3.zero, new Vector3(0.21f, 0.05f, 0.05f));
            float radius = Mathf.Max(mb.extents.y, mb.extents.z) * Scale * PickRadiusScale;

            Vector3 a = origin - transform.position, b = a + dir * maxDistance;
            var k0 = CellOf(Vector3.Min(a, b) - Vector3.one * 0.5f);
            var k1 = CellOf(Vector3.Max(a, b) + Vector3.one * 0.5f);
            float best = maxDistance;
            bool found = false;
            for (int kz = k0.y; kz <= k1.y; kz++)
                for (int kx = k0.x; kx <= k1.x; kx++)
                {
                    var key = new Vector2Int(kx, kz);
                    var cell = GetCell(key, true);
                    for (int pass = 0; pass < 3; pass++)
                    {
                        var lists = pass == 0 ? cell.Shell : pass == 1 ? cell.Wall : cell.Deep;
                        var idLists = pass == 0 ? cell.ShellIds : pass == 1 ? cell.WallIds : cell.DeepIds;
                        for (int g = 0; g < lists.Length; g++)
                        {
                            var list = lists[g];
                            for (int i = 0; i < list.Count; i++)
                            {
                                Matrix4x4 m = list[i];
                                Vector3 c = m.MultiplyPoint3x4(mb.center);
                                Vector3 half = m.MultiplyVector(new Vector3(mb.extents.x, 0f, 0f));
                                if (!RayCapsule(origin, dir, c - half, c + half, radius, out float t) || t >= best) continue;
                                best = t;
                                found = true;
                                pick = new Pick
                                {
                                    Cell = key, Id = idLists[g][i], Distance = t, Matrix = m, Kind = _kinds.KindOf(g),
                                    Pose = new Pose(m.GetColumn(3), m.rotation),
                                };
                            }
                        }
                    }
                }
            return found;
        }

        /// <summary>Takes the picked banana out of the pile for good (false if it is gone already).</summary>
        public bool TryRemovePicked(Pick pick, out Pose pose) => TryRemovePicked(pick, out pose, out _);

        /// <summary>As <see cref="TryRemovePicked(Pick, out Pose)"/>; also returns the banana's kind.</summary>
        public bool TryRemovePicked(Pick pick, out Pose pose, out BananaKind kind)
        {
            pose = pick.Pose;
            kind = pick.Kind;
            if (_field == null || !_cells.TryGetValue(pick.Cell, out var cell)) return false;
            for (int pass = 0; pass < 3; pass++)
            {
                var lists = pass == 0 ? cell.Shell : pass == 1 ? cell.Wall : cell.Deep;
                var idLists = pass == 0 ? cell.ShellIds : pass == 1 ? cell.WallIds : cell.DeepIds;
                for (int g = 0; g < lists.Length; g++)
                {
                    int index = idLists[g].IndexOf(pick.Id);
                    if (index < 0) continue;
                    RemoveAt(pick.Cell, lists[g], idLists[g], index, pose);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Highlights the given pick this frame (call every frame; null clears).</summary>
        public void SetHighlight(Pick? pick)
        {
            _hasHighlight = pick.HasValue;
            if (pick.HasValue) _highlight = pick.Value.Matrix * Matrix4x4.Scale(Vector3.one * 1.12f);
        }

        private void DrawHighlight(Camera cam, Mesh mesh)
        {
            if (!_hasHighlight || !IsFocus(cam)) return;
            Material mat = HighlightMaterial;
            if (mat == null)
            {
                if (_runtimeHighlight == null && BodyMaterials != null && BodyMaterials.Length > 0 && BodyMaterials[0] != null)
                {
                    _runtimeHighlight = new Material(BodyMaterials[0]) { name = "PileHighlight (runtime)", hideFlags = HideFlags.HideAndDontSave };
                    _runtimeHighlight.SetColor("_BaseColor", new Color(1f, 1f, 0.85f));
                    _runtimeHighlight.SetColor("_EmissionColor", new Color(1.1f, 0.85f, 0.2f));
                    _runtimeHighlight.EnableKeyword("_EMISSION");
                    _runtimeHighlight.enableInstancing = true;
                }
                mat = _runtimeHighlight;
            }
            if (mat == null) return;
            _highlightList.Clear();
            _highlightList.Add(_highlight);
            var rp = new RenderParams(mat)
            {
                camera = cam,
                worldBounds = BoundsAround(_highlight.GetColumn(3), 2f),
                layer = gameObject.layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
            };
            Graphics.RenderMeshInstanced(rp, mesh, 0, _highlightList, 1);
        }

        /// <summary>Ray (unit dir) vs capsule; distance to the entry point along the ray.</summary>
        private static bool RayCapsule(Vector3 o, Vector3 d, Vector3 p0, Vector3 p1, float r, out float t)
        {
            t = 0f;
            Vector3 u = p1 - p0, w = o - p0;
            float uu = Vector3.Dot(u, u), ud = Vector3.Dot(u, d), uw = Vector3.Dot(u, w), dw = Vector3.Dot(d, w);
            float den = uu - ud * ud; // |d| = 1
            float s = den > 1e-8f ? Mathf.Clamp01((uw - ud * dw) / den) : 0f; // segment param of the closest point
            Vector3 q = p0 + u * s;
            float tc = Vector3.Dot(q - o, d);
            if (tc < 0f) return false;
            Vector3 closest = o + d * tc;
            float d2 = (closest - q).sqrMagnitude;
            if (d2 > r * r) return false;
            t = Mathf.Max(0f, tc - Mathf.Sqrt(r * r - d2));
            return true;
        }
    }
}
