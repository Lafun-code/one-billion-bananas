using System.Collections.Generic;
using BillionBananas.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Draws every banana riding the <see cref="BuildGrid"/>'s belts (GPU instancing, one batch per kind group),
    /// the monkeys' waiting heaps and flying bananas, and the short fall of delivered ones into the pit.
    /// A bundle item (Count &gt; 1) shows as a little bunch.
    /// Pure visual: reads the network, never changes it.
    /// </summary>
    public sealed class BeltItemRenderer : MonoBehaviour
    {
        public BuildGrid Grid;
        public Mesh BananaMesh;
        public Material[] BodyMaterials = new Material[0];
        public Material TipMaterial;
        public BananaKindArt KindArt;
        public float BananaScale = 1f;
        [Tooltip("Lift above the belt surface (banana half thickness).")]
        public float Lift = 0.06f;
        [Tooltip("Yaw of the banana mesh relative to the travel direction (90 = lies across the belt).")]
        public float YawOffset = 90f;
        public float FallTime = 0.7f;
        public bool CastShadows = true;

        private struct Falling
        {
            public Vector3 From, Dir;
            public float Speed, RideTime;
            public Quaternion Heading;
            public BananaKind Kind;
            public float Age;
            public int Seed;
        }

        private static readonly Vector3[] BunchOffsets =
        {
            new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.06f, 0.05f), new Vector3(-0.06f, 0.05f, -0.05f),
        };

        private readonly List<Falling> _falling = new List<Falling>();
        private readonly List<Matrix4x4> _stationMatrices = new List<Matrix4x4>();
        private readonly List<BananaKind> _stationKinds = new List<BananaKind>();
        private List<Matrix4x4>[] _lists;
        private KindGroups _kinds;

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            if (Grid != null) Grid.Delivered += OnDelivered;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            if (Grid != null) Grid.Delivered -= OnDelivered;
        }

        private void OnDelivered(Vector3 at, Quaternion heading, BeltItem item)
        {
            if (_falling.Count > 1024) return;
            float speed = Mathf.Max(0.05f, Grid.Network.Speed); // horizontal, like the belts
            Vector3 dir = heading * Vector3.forward;                 // pitched up the ramp
            float horiz = Mathf.Max(0.1f, new Vector2(dir.x, dir.z).magnitude);
            _falling.Add(new Falling
            {
                From = at + heading * Vector3.up * Lift,
                Dir = dir,
                Heading = heading,
                Speed = speed / horiz,                  // along the slope, so it keeps the belt's horizontal pace
                RideTime = Grid.ConnectorRide / speed, // rides up the rest of the ramp, then drops off its end
                Kind = item.Kind,
                // Belt items are drawn one fixed step behind: start just as far back so the hand-over is seamless.
                Age = -(1f - Grid.Network.Interpolation) * BeltNetwork.Step,
                Seed = item.Id,
            });
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                var f = _falling[i];
                f.Age += dt;
                if (f.Age >= f.RideTime + FallTime) _falling.RemoveAt(i);
                else _falling[i] = f;
            }
        }

        private void EnsureLists()
        {
            _kinds = new KindGroups(BodyMaterials, KindArt);
            if (_lists != null && _lists.Length == _kinds.Count) return;
            _lists = new List<Matrix4x4>[_kinds.Count];
            for (int i = 0; i < _lists.Length; i++) _lists[i] = new List<Matrix4x4>(256);
        }

        private void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
        {
            if (Grid == null || BananaMesh == null || cam == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            EnsureLists();
            foreach (var l in _lists) l.Clear();

            var scale = Vector3.one * BananaScale;
            Quaternion lie = Quaternion.Euler(0f, YawOffset, 0f) * Quaternion.Euler(90f, 0f, 0f); // mesh curves in XY: lay it flat
            Bounds bounds = default;
            bool any = false;

            // The network moves in fixed 20 Hz steps; draw each item part-way back along its last step so it
            // glides every frame (otherwise it hops every few frames and looks like it shakes).
            float lag = 1f - Grid.Network.Interpolation;
            foreach (var piece in Grid.Network.Pieces)
            {
                var items = piece.Items;
                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i];
                    Vector3 p = Grid.ItemPosition(piece, it.Progress - it.Moved * lag, out Quaternion heading) + heading * Vector3.up * Lift;
                    Quaternion r = heading * lie;
                    int g = _kinds.GroupOf(it.Kind, it.Id); // stable look while it rides (index / cell change)
                    int n = it.Count > 1 ? BunchOffsets.Length : 1;
                    for (int b = 0; b < n; b++)
                        _lists[g].Add(Matrix4x4.TRS(p + heading * BunchOffsets[b], r * Quaternion.Euler(0f, b * 35f, 0f), scale));
                    Encapsulate(ref bounds, ref any, p);
                }
            }

            // Monkey stations: waiting heaps and bananas flying over by magic.
            _stationMatrices.Clear();
            _stationKinds.Clear();
            foreach (var st in Grid.Stations) if (st != null) st.CollectVisuals(_stationMatrices, _stationKinds, BananaScale);
            for (int i = 0; i < _stationMatrices.Count; i++)
            {
                int g = _kinds.GroupOf(_stationKinds[i], i);
                _lists[g].Add(_stationMatrices[i]);
                Encapsulate(ref bounds, ref any, _stationMatrices[i].GetColumn(3));
            }

            const float gravity = 9.81f;
            foreach (var f in _falling)
            {
                Vector3 p = f.From + f.Dir * (f.Speed * f.Age);
                Quaternion r = f.Heading * lie;
                float t = f.Age - f.RideTime;
                if (t > 0f)
                {
                    p += Vector3.down * (0.5f * gravity * t * t);
                    r = f.Heading * Quaternion.Euler(t * 260f, 0f, 0f) * lie; // tips over the end
                }
                int g = _kinds.GroupOf(f.Kind, f.Seed);
                _lists[g].Add(Matrix4x4.TRS(p, r, scale));
                Encapsulate(ref bounds, ref any, p);
            }
            if (!any) return;
            bounds.Expand(2f);

            for (int g = 0; g < _lists.Length; g++)
            {
                var list = _lists[g];
                if (list.Count == 0) continue;
                Material body = _kinds.Body(g, BodyMaterials);
                Material tip = _kinds.Tip(g, TipMaterial);
                Mesh mesh = _kinds.MeshFor(g, BananaMesh, lod0: true);
                if (body != null) Draw(cam, body, mesh, 0, list, bounds);
                if (tip != null && mesh.subMeshCount > 1) Draw(cam, tip, mesh, 1, list, bounds);
            }
        }

        private static void Encapsulate(ref Bounds b, ref bool any, Vector3 p)
        {
            if (!any) { b = new Bounds(p, Vector3.one); any = true; }
            else b.Encapsulate(p);
        }

        private void Draw(Camera cam, Material mat, Mesh mesh, int submesh, List<Matrix4x4> list, Bounds bounds)
        {
            var rp = new RenderParams(mat)
            {
                camera = cam,
                worldBounds = bounds,
                layer = gameObject.layer,
                shadowCastingMode = CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
            };
            Graphics.RenderMeshInstanced(rp, mesh, submesh, list);
        }
    }
}
