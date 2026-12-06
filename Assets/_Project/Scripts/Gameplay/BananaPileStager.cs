using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Optimizasyon L1: sizes the visual pile (instanced shell + core Dome mesh/collider) by the current
    /// <see cref="GameSession.PileStage"/>. A stage change rebuilds the shell at the new size once and
    /// tweens a visual-only scale from the old size (ease-out-back, height lags a little → squash and settle).
    /// The visual builds its own skin mesh and walkable collider from its height field; the optional Dome (old
    /// collider dome) is only scaled/hidden along.
    /// The last banana lies alone on the sand where the heap was.
    /// </summary>
    public sealed class BananaPileStager : MonoBehaviour
    {
        public GameSession Session;
        public BananaPileVisual Visual;
        [Tooltip("Optional legacy dome (collider); its scene scale is the 100% size. The mountain visual builds its own collider.")]
        public Transform Dome;
        [Tooltip("Pile size factor reported for the last-banana stage (confetti / dust ring size).")]
        public float MoundScale = 0.05f;
        [Tooltip("Height of the lone last banana above the pile base (it lies on the sand).")]
        public float LastBananaHeight = 0.06f;
        public float TweenDuration = 1.1f;
        [Tooltip("Extra delay of the vertical part of the tween (0..1 of the duration).")]
        [Range(0f, 0.5f)] public float VerticalLag = 0.18f;

        private Vector3 _domeBase;
        private bool _domeBaseKnown;
        private int _stage = -1;
        private float _fromRatio = 1f;
        private float _tweenT = 1f;

        public int ShownStage => _stage;

        /// <summary>World position of the pile top for the stage being shown (confetti spawn point).</summary>
        public Vector3 TopPosition
        {
            get
            {
                if (_stage == PileStages.LastBanana) return transform.position + Vector3.up * LastBananaHeight;
                float h = Dome != null ? _domeBase.y * 0.5f * StageScale(_stage) : 0f;
                if (Visual != null && _stage < PileStages.LastBanana)
                    h = Mathf.Max(h, Visual.PeakHeight > 0f ? Visual.PeakHeight : Visual.Height * StageScale(_stage));
                return transform.position + Vector3.up * h;
            }
        }

        /// <summary>Base radius of the pile for the shown stage (dust ring size).</summary>
        public float CurrentRadius =>
            Visual != null ? Visual.Radius * Mathf.Max(StageScale(_stage), MoundScale) : 1f;

        public bool IsTweening => _tweenT < 1f;

        private void Awake()
        {
            CacheDome();
            if (Dome != null)
                foreach (var r in Dome.GetComponents<Renderer>()) r.enabled = false; // collision only
        }

        private void CacheDome()
        {
            if (_domeBaseKnown || Dome == null) return;
            _domeBase = Dome.localScale;
            _domeBaseKnown = true;
        }

        private void OnEnable()
        {
            if (Session != null) Session.PileStageChanged += OnStageChanged;
        }

        private void OnDisable()
        {
            if (Session != null) Session.PileStageChanged -= OnStageChanged;
        }

        private void Start()
        {
            if (Session != null) Apply(Session.PileStage, false);
        }

        private void OnStageChanged(int previous, int current) => Apply(current, true);

        public float StageScale(int stage)
        {
            if (stage == PileStages.LastBanana) return MoundScale;
            if (stage >= PileStages.Empty || stage < 0) return stage < 0 ? 1f : 0f;
            return PileStages.LinearScale(stage);
        }

        /// <summary>Shows the given stage; with <paramref name="animate"/> the size tweens from the old one.</summary>
        public void Apply(int stage, bool animate)
        {
            CacheDome();
            float oldScale = _stage < 0 ? StageScale(stage) : CurrentDrawnScale();
            _stage = stage;
            float newScale = StageScale(stage);

            if (Visual != null)
            {
                if (stage == PileStages.LastBanana) Visual.SetSingleBanana(LastBananaHeight);
                else Visual.SetShapeScale(newScale);
            }
            if (Dome != null) Dome.gameObject.SetActive(stage < PileStages.LastBanana);

            _fromRatio = newScale > 1e-4f ? Mathf.Clamp(oldScale / newScale, 0.05f, 30f) : 1f;
            _tweenT = animate && !Mathf.Approximately(_fromRatio, 1f) ? 0f : 1f;
            ApplyDraw();
        }

        private float CurrentDrawnScale()
        {
            float s = StageScale(_stage);
            if (_tweenT >= 1f) return s;
            return s * Mathf.LerpUnclamped(_fromRatio, 1f, EaseOutBack(_tweenT));
        }

        private void Update()
        {
            if (_tweenT >= 1f) return;
            _tweenT = Mathf.Min(1f, _tweenT + Time.deltaTime / Mathf.Max(0.01f, TweenDuration));
            ApplyDraw();
        }

        private void ApplyDraw()
        {
            float h = Mathf.LerpUnclamped(_fromRatio, 1f, EaseOutBack(_tweenT));
            float vT = Mathf.Clamp01((_tweenT - VerticalLag) / (1f - VerticalLag));
            float v = Mathf.LerpUnclamped(_fromRatio, 1f, EaseOutBack(vT));
            if (_tweenT >= 1f) h = v = 1f;

            // The single last banana is not scaled with the mound.
            if (Visual != null) Visual.DrawScale = _stage == PileStages.LastBanana ? Vector3.one : new Vector3(h, v, 1f);
            if (Dome != null && _stage < PileStages.LastBanana)
            {
                float s = StageScale(_stage);
                Dome.localScale = new Vector3(_domeBase.x * s * h, _domeBase.y * s * v, _domeBase.z * s * h);
            }
        }

        public static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float m = k - 1f;
            return 1f + c3 * m * m * m + c1 * m * m;
        }
    }
}
