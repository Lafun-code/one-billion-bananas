using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Sound layer of the feedback bundles: a small pool of one-shot AudioSources plus a looping wave
    /// ambience. Any clip left empty is replaced by a <see cref="PlaceholderSynth"/> sound at startup,
    /// so real assets can be dropped in later without code changes.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        public AudioClip Grab;
        public AudioClip Throw;
        public AudioClip Sell;
        public AudioClip Coin;
        public AudioClip StageUp;
        public AudioClip WavesLoop;
        [Range(0f, 1f)] public float SfxVolume = 0.8f;
        [Range(0f, 1f)] public float AmbienceVolume = 0.35f;
        public int Voices = 10;
        [Tooltip("Positional sounds: 0 = 2D, 1 = fully 3D.")]
        [Range(0f, 1f)] public float SpatialBlend = 0.6f;

        private AudioSource[] _voices;
        private int _next;
        private AudioSource _ambience;

        public AudioSource Ambience => _ambience;

        private void Awake()
        {
            Grab = Grab != null ? Grab : Make(PlaceholderSynth.Kind.Grab, "ph_grab");
            Throw = Throw != null ? Throw : Make(PlaceholderSynth.Kind.Throw, "ph_throw");
            Sell = Sell != null ? Sell : Make(PlaceholderSynth.Kind.Sell, "ph_sell");
            Coin = Coin != null ? Coin : Make(PlaceholderSynth.Kind.Coin, "ph_coin");
            StageUp = StageUp != null ? StageUp : Make(PlaceholderSynth.Kind.StageUp, "ph_stage_up");
            WavesLoop = WavesLoop != null ? WavesLoop : Make(PlaceholderSynth.Kind.Waves, "ph_waves");

            _voices = new AudioSource[Mathf.Max(1, Voices)];
            for (int i = 0; i < _voices.Length; i++)
            {
                var go = new GameObject("Voice" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 6f;
                src.maxDistance = 60f;
                src.dopplerLevel = 0f;
                _voices[i] = src;
            }

            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.clip = WavesLoop;
            _ambience.loop = true;
            _ambience.playOnAwake = false;
            _ambience.spatialBlend = 0f;
            _ambience.volume = AmbienceVolume;
        }

        private void Start()
        {
            if (_ambience != null && _ambience.clip != null) _ambience.Play();
        }

        private static AudioClip Make(PlaceholderSynth.Kind kind, string name) => MakeClip(kind, name);

        /// <summary>Builds a placeholder clip (for components that need extra sounds).</summary>
        public static AudioClip MakeClip(PlaceholderSynth.Kind kind, string name)
        {
            float[] data = PlaceholderSynth.Make(kind);
            var clip = AudioClip.Create(name, data.Length, 1, PlaceholderSynth.DefaultSampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Non-positional one-shot (player's own actions).</summary>
        public void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f) => Play(clip, null, volume, pitch);

        /// <summary>Positional one-shot (blended by <see cref="SpatialBlend"/>).</summary>
        public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f) =>
            Play(clip, position, volume, pitch);

        private void Play(AudioClip clip, Vector3? position, float volume, float pitch)
        {
            if (clip == null || _voices == null) return;
            var src = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            src.Stop();
            src.clip = clip;
            src.pitch = pitch;
            src.volume = Mathf.Clamp01(volume * SfxVolume);
            src.spatialBlend = position.HasValue ? SpatialBlend : 0f;
            if (position.HasValue) src.transform.position = position.Value;
            src.Play();
        }
    }
}
