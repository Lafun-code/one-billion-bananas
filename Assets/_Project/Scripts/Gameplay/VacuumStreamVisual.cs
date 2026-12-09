using BillionBananas.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Bananas flying into / out of the vacuum nozzle, drawn with Graphics.RenderMeshInstanced (no GameObjects or
    /// physics, Optimizasyon L4). Sucked bananas start at a real pile pose, speed up along a curve into the
    /// (moving) nozzle and shrink into it; dumped bananas leave the nozzle on an arc and drop into the pit.
    /// Purely visual: the count lives in <see cref="VacuumGun"/>.
    /// </summary>
    public sealed class VacuumStreamVisual : MonoBehaviour
    {
        public Mesh BananaMesh;
        [Tooltip("One material per tint variant (instancing enabled); submesh 0.")]
        public Material[] BodyMaterials = new Material[0];
        [Tooltip("Submesh 1 (stem/tip).")]
        public Material TipMaterial;
        [Tooltip("Unripe / golden / emerald look (empty = all normal).")]
        public BananaKindArt KindArt;
        [Tooltip("Where sucked bananas fly to and dumped ones leave from (the nozzle mouth).")]
        public Transform Nozzle;
        public int MaxFlying = 300;
        public float BananaScale = 2.2f;
        [Tooltip("Seconds a sucked banana needs for one metre of distance (plus SuckMinTime).")]
        public float SuckTimePerMetre = 0.06f;
        public float SuckMinTime = 0.18f;
        public float DumpTimePerMetre = 0.07f;
        public float DumpMinTime = 0.35f;
        [Tooltip("How far a dumped banana falls below the pit target before it disappears.")]
        public float DumpSink = 2.5f;
        public bool CastShadows = true;

        private struct Flyer
        {
            public bool Dump;
            public BananaKind Kind;
            public Vector3 From, Ctrl, To;
            public float T, Duration;
            public Quaternion Rot;
            public Vector3 SpinAxis;
            public float Spin;
        }

        private Flyer[] _flyers;
        private int _count;
        private Matrix4x4[][] _world;
        private int[] _groupCounts;
        private Mesh _fallback;

        public int Flying => _count;

        private void OnEnable()
        {
            Ensure();
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            _count = 0; // a dropped / hidden vacuum shows no frozen bananas
        }

        private void OnDestroy()
        {
            if (_fallback != null) Destroy(_fallback);
        }

        private void Ensure(bool regroup = false)
        {
            int max = Mathf.Max(1, MaxFlying);
            if (regroup && _flyers != null && _flyers.Length == max)
            {
                int n = new KindGroups(BodyMaterials, KindArt).Count;
                _world = new Matrix4x4[n][];
                for (int g = 0; g < n; g++) _world[g] = new Matrix4x4[max];
                _groupCounts = new int[n];
                return;
            }
            if (_flyers != null && _flyers.Length == max) return;
            _flyers = new Flyer[max];
            int groups = new KindGroups(BodyMaterials, KindArt).Count;
            _world = new Matrix4x4[groups][];
            for (int g = 0; g < groups; g++) _world[g] = new Matrix4x4[max];
            _groupCounts = new int[groups];
            _count = 0;
        }

        private Vector3 NozzlePos => Nozzle != null ? Nozzle.position : transform.position;

        /// <summary>A banana leaves the pile at <paramref name="pose"/> and flies into the nozzle.</summary>
        public void LaunchSuck(Pose pose) => LaunchSuck(pose, BananaKind.Normal);

        /// <summary>A banana of <paramref name="kind"/> leaves the pile at <paramref name="pose"/> and flies into the nozzle.</summary>
        public void LaunchSuck(Pose pose, BananaKind kind)
        {
            Ensure();
            if (_count >= _flyers.Length) return;
            Vector3 to = NozzlePos;
            float d = Vector3.Distance(pose.position, to);
            // Bulge sideways/up so a burst reads as a swirling stream, not a straight line.
            Vector3 side = Vector3.Cross(to - pose.position, Vector3.up).normalized * Random.Range(-0.6f, 0.6f);
            _flyers[_count++] = new Flyer
            {
                Dump = false,
                Kind = kind,
                From = pose.position,
                Ctrl = Vector3.Lerp(pose.position, to, 0.35f) + Vector3.up * Random.Range(0.3f, 0.9f) + side * d * 0.15f,
                To = to,
                T = 0f,
                Duration = SuckMinTime + d * SuckTimePerMetre * Random.Range(0.85f, 1.15f),
                Rot = pose.rotation,
                SpinAxis = Random.onUnitSphere,
                Spin = Random.Range(400f, 900f),
            };
        }

        /// <summary>A banana leaves the nozzle and arcs down onto <paramref name="target"/> (inside the pit).</summary>
        public void LaunchDump(Vector3 target) => LaunchDump(target, BananaKind.Normal);

        /// <summary>A banana of <paramref name="kind"/> leaves the nozzle and arcs down onto <paramref name="target"/>.</summary>
        public void LaunchDump(Vector3 target, BananaKind kind)
        {
            Ensure();
            if (_count >= _flyers.Length) return;
            Vector3 from = NozzlePos;
            Vector3 to = target + Vector3.down * DumpSink;
            float d = Vector3.Distance(from, target);
            _flyers[_count++] = new Flyer
            {
                Dump = true,
                Kind = kind,
                From = from,
                Ctrl = Vector3.Lerp(from, target, 0.5f) + Vector3.up * (0.6f + d * 0.25f),
                To = to,
                T = 0f,
                Duration = DumpMinTime + d * DumpTimePerMetre * Random.Range(0.9f, 1.1f),
                Rot = Random.rotation,
                SpinAxis = Random.onUnitSphere,
                Spin = Random.Range(200f, 500f),
            };
        }

        private void Update()
        {
            if (_count == 0) return;
            float dt = Time.deltaTime;
            Vector3 nozzle = NozzlePos;
            for (int i = 0; i < _count; i++)
            {
                ref Flyer f = ref _flyers[i];
                f.T += dt / Mathf.Max(0.01f, f.Duration);
                if (!f.Dump) f.To = nozzle; // the player keeps moving while bananas are in the air
                f.Rot = Quaternion.AngleAxis(f.Spin * dt, f.SpinAxis) * f.Rot;
                if (f.T >= 1f) _flyers[i--] = _flyers[--_count]; // swap-remove
            }
        }

        private static Vector3 Bezier(Vector3 a, Vector3 c, Vector3 b, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * c + t * t * b;
        }

        private void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
        {
            if (_count == 0 || cam == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            Mesh mesh = BananaMesh;
            if (mesh == null)
            {
                if (_fallback == null)
                {
                    _fallback = ProceduralBananaMesh.Build(ProceduralBananaMesh.Lod1Segments);
                    _fallback.hideFlags = HideFlags.HideAndDontSave;
                }
                mesh = _fallback;
            }

            var kinds = new KindGroups(BodyMaterials, KindArt);
            int groups = _world.Length;
            if (kinds.Count != groups) { Ensure(true); groups = _world.Length; }
            for (int g = 0; g < groups; g++) _groupCounts[g] = 0;
            Vector3 min = NozzlePos, max = min;
            for (int i = 0; i < _count; i++)
            {
                var f = _flyers[i];
                float t = Mathf.Clamp01(f.T);
                Vector3 p;
                float s;
                if (f.Dump)
                {
                    p = Bezier(f.From, f.Ctrl, f.To, t);
                    s = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(t * 4f)); // pops out of the narrow nozzle
                }
                else
                {
                    float e = t * t; // accelerates towards the nozzle
                    p = Bezier(f.From, f.Ctrl, f.To, e);
                    s = Mathf.Lerp(1f, 0.25f, e * e);
                }
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
                int g = kinds.GroupOf(f.Kind, i);
                _world[g][_groupCounts[g]++] = Matrix4x4.TRS(p, f.Rot, Vector3.one * (BananaScale * s));
            }
            var bounds = new Bounds((min + max) * 0.5f, max - min + Vector3.one);

            for (int g = 0; g < groups; g++)
            {
                if (_groupCounts[g] == 0) continue;
                Material body = kinds.Body(g, BodyMaterials);
                Material tip = kinds.Tip(g, TipMaterial);
                Mesh m = kinds.MeshFor(g, mesh);
                if (body != null) Draw(cam, body, m, 0, _world[g], _groupCounts[g], bounds);
                if (tip != null && m.subMeshCount > 1) Draw(cam, tip, m, 1, _world[g], _groupCounts[g], bounds);
            }
        }

        private void Draw(Camera cam, Material mat, Mesh mesh, int submesh, Matrix4x4[] list, int count, Bounds bounds)
        {
            var rp = new RenderParams(mat)
            {
                camera = cam,
                worldBounds = bounds,
                layer = gameObject.layer,
                shadowCastingMode = CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
            };
            Graphics.RenderMeshInstanced(rp, mesh, submesh, list, count, 0);
        }
    }
}
