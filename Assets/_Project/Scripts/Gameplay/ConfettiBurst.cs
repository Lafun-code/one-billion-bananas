using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Pile-stage celebration VFX: a confetti fountain from the pile top plus a sand-dust ring at its base.
    /// Two ParticleSystems built once in code and reused (pooled by nature: Emit, no Instantiate).
    /// </summary>
    public sealed class ConfettiBurst : MonoBehaviour
    {
        [Tooltip("Unlit particle material with vertex colour (e.g. URP Particles/Unlit).")]
        public Material Material;
        public int ConfettiCount = 160;
        public int DustCount = 60;
        public Color[] Colors =
        {
            new Color(1f, 0.83f, 0.23f), new Color(1f, 0.49f, 0.19f), new Color(0.24f, 0.78f, 0.45f),
            new Color(0.2f, 0.62f, 0.95f), new Color(0.95f, 0.3f, 0.55f), Color.white,
        };
        public Color DustColor = new Color(0.95f, 0.87f, 0.65f, 0.7f);

        private ParticleSystem _confetti;
        private ParticleSystem _dust;

        public ParticleSystem Confetti => _confetti;
        public ParticleSystem Dust => _dust;

        private void Awake()
        {
            _confetti = Build("Confetti", true);
            _dust = Build("Dust", false);
        }

        /// <summary>Fires confetti at <paramref name="top"/> and a dust ring of <paramref name="radius"/> around <paramref name="basePos"/>.</summary>
        public void Play(Vector3 top, Vector3 basePos, float radius)
        {
            if (_confetti == null) Awake();
            _confetti.transform.position = top;
            _confetti.Emit(ConfettiCount);

            _dust.transform.position = basePos + Vector3.up * 0.2f;
            var shape = _dust.shape;
            shape.radius = Mathf.Max(0.5f, radius);
            _dust.Emit(DustCount);
        }

        private ParticleSystem Build(string name, bool confetti)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = confetti ? ConfettiCount * 3 : DustCount * 3;
            var emission = ps.emission;
            emission.enabled = false; // only Emit()
            var shape = ps.shape;
            shape.enabled = true;

            if (confetti)
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 15f);
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
                main.startSizeY = new ParticleSystem.MinMaxCurve(0.1f, 0.16f);
                main.startSizeZ = 1f;
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = 0.45f;
                main.startColor = new ParticleSystem.MinMaxGradient(Palette()) { mode = ParticleSystemGradientMode.RandomColor };
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 38f;
                shape.radius = 0.6f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                var drag = ps.limitVelocityOverLifetime;
                drag.enabled = true;
                drag.drag = 1.6f;
                drag.limit = 100f;
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-8f, 8f);
                rot.y = new ParticleSystem.MinMaxCurve(-8f, 8f);
                rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 1.2f;
                noise.frequency = 0.6f;
            }
            else
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
                main.startColor = DustColor;
                main.gravityModifier = -0.05f;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.rotation = new Vector3(-90f, 0f, 0f);
                shape.radiusThickness = 0.1f;
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            if (confetti) r.alignment = ParticleSystemRenderSpace.Local;
            r.sharedMaterial = Material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        private Gradient Palette()
        {
            var g = new Gradient { mode = GradientMode.Fixed };
            int n = Mathf.Clamp(Colors.Length, 1, 8);
            var keys = new GradientColorKey[n];
            for (int i = 0; i < n; i++) keys[i] = new GradientColorKey(Colors[i], (i + 1f) / n);
            g.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}
