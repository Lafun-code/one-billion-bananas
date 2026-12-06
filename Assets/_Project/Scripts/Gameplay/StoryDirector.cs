using System;
using System.Collections.Generic;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Tells the story while the player works (never takes control): queues <see cref="StoryScript"/> lines on
    /// game events — start, first banana in the pit, first time a pile stage is reached, first time an upgrade is
    /// bought — plus occasional barks (pit, idle). Petra mumbles and nods as she talks. UI listens to <see cref="Said"/>.
    /// Purely presentational: reads GameSession events, changes no state.
    /// </summary>
    public sealed class StoryDirector : MonoBehaviour
    {
        public GameSession Session;
        public SellBox Pit;
        public GameAudio Audio;
        [Tooltip("Petra (CharacterIdle) — nods while talking, voice comes from her position.")]
        public CharacterIdle Petra;

        [Header("Barks")]
        public float PitBarkChance = 0.12f;
        public float BarkCooldown = 25f;
        public float IdleAfter = 50f;
        public float IntroDelay = 1.5f;

        private readonly Queue<StoryLine> _queue = new Queue<StoryLine>();
        private readonly HashSet<string> _seenUpgrades = new HashSet<string>();
        private readonly System.Random _rng = new System.Random(5);
        private float _lineTimer;
        private float _lastBark = -100f;
        private float _lastProgress;
        private bool _firstPitDone;
        private bool _introQueued;
        private float _introAt;
        private AudioClip _mumble;

        /// <summary>A line starts (UI shows it for line.Duration seconds).</summary>
        public event Action<StoryLine> Said;

        public bool Busy => _lineTimer > 0f || _queue.Count > 0;

        /// <summary>While true (finale) only explicit <see cref="Say"/> calls speak: no event lines or barks.</summary>
        public bool Muted { get; set; }

        private void OnEnable()
        {
            if (Session != null)
            {
                Session.PileStageReached += OnStage;
                Session.Upgrades.Changed += OnUpgrades;
                Session.Prestiged += OnPrestiged;
            }
            if (Pit != null) Pit.Sold += OnPitSold;
        }

        private void OnDisable()
        {
            if (Session != null)
            {
                Session.PileStageReached -= OnStage;
                Session.Upgrades.Changed -= OnUpgrades;
                Session.Prestiged -= OnPrestiged;
            }
            if (Pit != null) Pit.Sold -= OnPitSold;
        }

        private void Start()
        {
            _mumble = Audio != null ? GameAudio.MakeClip(PlaceholderSynth.Kind.Mumble, "ph_mumble") : null;
            _introAt = Time.time + IntroDelay;
            _introQueued = false;
            _lastProgress = Time.time;
            RememberUpgrades();
        }

        /// <summary>Queues a line (public so the finale can speak through the same channel).</summary>
        public void Say(StoryLine line, bool interrupt = false)
        {
            if (interrupt)
            {
                _queue.Clear();
                _lineTimer = 0f;
            }
            _queue.Enqueue(line);
        }

        public void Say(StoryLine[] lines)
        {
            if (lines == null) return;
            foreach (var l in lines) Say(l);
        }

        private void Update()
        {
            if (!_introQueued && Time.time >= _introAt && Session != null)
            {
                _introQueued = true;
                Say(StoryScript.Intro(Session.Legends));
            }

            if (_lineTimer > 0f) _lineTimer -= Time.deltaTime;
            if (_lineTimer <= 0f && _queue.Count > 0) Speak(_queue.Dequeue());

            if (!Muted && Session != null && Session.PileStage < PileStages.Empty &&
                Time.time - _lastProgress > IdleAfter && Time.time - _lastBark > BarkCooldown && !Busy)
            {
                _lastBark = Time.time;
                _lastProgress = Time.time;
                Say(new StoryLine(StoryScript.Petra, Pick(StoryScript.IdleBarks), 2.6f));
            }
        }

        private void Speak(StoryLine line)
        {
            _lineTimer = line.Duration + 0.35f;
            Said?.Invoke(line);
            if (line.Speaker == StoryScript.Petra)
            {
                if (Petra != null) Petra.Talk(line.Duration);
                if (Audio != null && _mumble != null)
                {
                    float pitch = 0.92f + (float)_rng.NextDouble() * 0.16f;
                    if (Petra != null) Audio.PlayAt(_mumble, Petra.transform.position, 0.9f, pitch);
                    else Audio.Play2D(_mumble, 0.7f, pitch);
                }
            }
        }

        private void OnPitSold(long count, Vector3 position)
        {
            _lastProgress = Time.time;
            if (Muted) return;
            if (!_firstPitDone)
            {
                _firstPitDone = true;
                Say(StoryScript.FirstPit);
                _lastBark = Time.time;
                return;
            }
            if (!Busy && Time.time - _lastBark > BarkCooldown && _rng.NextDouble() < PitBarkChance)
            {
                _lastBark = Time.time;
                Say(new StoryLine(StoryScript.Petra, Pick(StoryScript.PitBarks), 2f));
            }
        }

        private void OnStage(int stage)
        {
            _lastProgress = Time.time;
            if (!Muted) Say(StoryScript.ForStage(stage));
        }

        private void OnUpgrades()
        {
            if (Session == null || Session.Catalog == null) return;
            foreach (var def in Session.Catalog)
            {
                if (def == null || Session.Upgrades.GetLevel(def) == 0 || !_seenUpgrades.Add(def.Id)) continue;
                if (!Muted && StoryScript.TryForUpgrade(def.Id, out StoryLine line)) Say(line);
            }
        }

        private void RememberUpgrades()
        {
            if (Session == null || Session.Catalog == null) return;
            foreach (var def in Session.Catalog)
                if (def != null && Session.Upgrades.GetLevel(def) > 0) _seenUpgrades.Add(def.Id);
        }

        private void OnPrestiged()
        {
            _seenUpgrades.Clear();
            _firstPitDone = false;
            _queue.Clear();
            _lineTimer = 0f;
            Muted = false;
            _introAt = Time.time + IntroDelay;
            _introQueued = false;
            _lastProgress = Time.time;
        }

        private string Pick(string[] list) => list[_rng.Next(list.Length)];
    }
}
