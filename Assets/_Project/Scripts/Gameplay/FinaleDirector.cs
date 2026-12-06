using System;
using System.Collections;
using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// The ending (Docs/Hikaye "Final — idam"): when the last banana is in the pit, control is taken, Petra
    /// breaks her word, the guards walk the player to the pit and throw them in, the screen goes black,
    /// "1.000.000.000 muz. 1 köle." and the stats. <see cref="RequestNewSlave"/> starts the prestige run.
    /// Local presentation only; the trigger is GameSession.Completed. UI listens to the events.
    /// </summary>
    public sealed class FinaleDirector : MonoBehaviour
    {
        public GameSession Session;
        public StoryDirector Story;
        public GameAudio Audio;
        public FirstPersonController Player;
        public PlayerHands Hands;
        public UpgradeTerminal Terminal;
        public CharacterIdle Petra;
        public Transform[] Guards = new Transform[0];
        [Tooltip("Centre of the pit hole (world).")]
        public Transform Pit;
        [Tooltip("Side of the pit the guards march to (world XZ) — the free side, away from the sign and machines.")]
        public Vector3 EdgeDirection = new Vector3(1f, 0f, -1f);

        [Header("Timing")]
        public float GuardWalkTime = 2.2f;
        public float MarchTime = 2.8f;
        public float FallTime = 1.9f;
        public float CardTime = 3.8f;

        /// <summary>Control was taken: the finale is playing (hide the HUD).</summary>
        public event Action Started;
        /// <summary>(target alpha 0..1, seconds) — full-screen black.</summary>
        public event Action<float, float> FadeRequested;
        /// <summary>Big centred text on black ("" hides it).</summary>
        public event Action<string> CardShown;
        /// <summary>Run finished: stats of the run, Efsane count after prestige.</summary>
        public event Action<RunStats, int> StatsShown;
        /// <summary>Finale screens closed (new run started).</summary>
        public event Action Closed;

        public bool Running { get; private set; }

        private Vector3 _spawnPos;
        private float _spawnYaw;
        private Vector3[] _guardPos;
        private Quaternion[] _guardRot;
        private AudioClip _horn;

        private void OnEnable()
        {
            if (Session != null) Session.Completed += OnCompleted;
        }

        private void OnDisable()
        {
            if (Session != null) Session.Completed -= OnCompleted;
        }

        private void Start()
        {
            if (Player != null)
            {
                _spawnPos = Player.transform.position;
                _spawnYaw = Player.transform.eulerAngles.y;
            }
            _guardPos = new Vector3[Guards.Length];
            _guardRot = new Quaternion[Guards.Length];
            for (int i = 0; i < Guards.Length; i++)
            {
                if (Guards[i] == null) continue;
                _guardPos[i] = Guards[i].position;
                _guardRot[i] = Guards[i].rotation;
            }
            _horn = GameAudio.MakeClip(PlaceholderSynth.Kind.Horn, "ph_horn");
        }

        private void OnCompleted()
        {
            if (!Running) StartCoroutine(Run());
        }

        /// <summary>"Yeni Köle" button: prestige, then the player wakes up at the dock as the new slave.</summary>
        public void RequestNewSlave()
        {
            if (Session == null || !Session.RequestPrestige()) return;
            RestoreWorld();
            CardShown?.Invoke("");
            Closed?.Invoke();
            FadeRequested?.Invoke(0f, 1.2f);
            Running = false;
        }

        private IEnumerator Run()
        {
            Running = true;
            if (Story != null) Story.Muted = true;
            TakeControl();
            Started?.Invoke();
            yield return new WaitForSeconds(1.2f); // let "Yığın bitti!" land

            // Face Petra.
            if (Petra != null) yield return TurnPlayerTo(Petra.transform.position + Vector3.up * 1.4f, 1.2f);
            for (int i = 0; i < StoryScript.FinaleOpening.Length; i++)
                yield return SayAndWait(StoryScript.FinaleOpening[i], i == 0); // the first line cuts off anything queued

            // The guards come down from the throne and stand at the player's sides.
            yield return MoveGuards(GuardSlots(Player.transform.position, Player.transform.rotation), GuardWalkTime);

            // March to the pit edge.
            Vector3 pit = Pit != null ? Pit.position : Vector3.zero;
            Vector3 from = Player.transform.position;
            Vector3 away = new Vector3(EdgeDirection.x, 0f, EdgeDirection.z);
            if (away.sqrMagnitude < 0.01f) away = Vector3.back;
            Vector3 edge = new Vector3(pit.x, from.y, pit.z) + away.normalized * 2.7f;
            Quaternion faceIn = Quaternion.LookRotation(-away.normalized);
            float t = 0f;
            Quaternion startRot = Player.transform.rotation;
            while (t < MarchTime)
            {
                t += Time.deltaTime;
                float k = Smooth(t / MarchTime);
                Player.transform.position = Vector3.Lerp(from, edge, k) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 9f)) * 0.04f;
                Player.transform.rotation = Quaternion.Slerp(startRot, faceIn, Mathf.Clamp01(k * 2f));
                PlaceGuards(GuardSlots(Player.transform.position, Player.transform.rotation), 1f);
                yield return null;
            }
            yield return TurnPlayerTo(Petra != null ? Petra.transform.position + Vector3.up * 1.4f : pit, 0.8f);
            yield return SayAndWait(StoryScript.FinaleVerdict);

            // Thrown in: up over the rim, then down into the dark.
            yield return TurnPlayerTo(new Vector3(pit.x, 0f, pit.z), 0.5f);
            Vector3 lift0 = Player.transform.position;
            Vector3 lift1 = new Vector3(pit.x, 1.3f, pit.z);
            t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.6f);
                Player.transform.position = Vector3.Lerp(lift0, lift1, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
                yield return null;
            }
            FadeRequested?.Invoke(1f, FallTime * 0.55f);
            t = 0f;
            float yaw = Player.transform.eulerAngles.y;
            while (t < FallTime)
            {
                t += Time.deltaTime;
                float k = t / FallTime;
                Player.transform.position = lift1 + Vector3.down * (k * k * 12f);
                Player.SetLook(yaw + k * 140f, Mathf.Lerp(40f, 85f, k));
                yield return null;
            }

            CardShown?.Invoke(StoryScript.FinaleCard);
            yield return new WaitForSeconds(CardTime);
            if (Audio != null && _horn != null) Audio.Play2D(_horn, 0.8f);
            CardShown?.Invoke("");
            StatsShown?.Invoke(Session.Stats, Session.Legends + 1);
        }

        private void TakeControl()
        {
            if (Terminal != null)
            {
                Terminal.SetOpen(false);
                Terminal.enabled = false;
            }
            if (Hands != null)
            {
                Hands.DropAll();
                if (Hands.HeldWheelbarrow != null) Hands.ReleaseWheelbarrow();
                if (Hands.HeldBucket != null) Hands.DropBucket();
                Hands.SetInputEnabled(false);
            }
            if (Player != null)
            {
                Player.SetInputEnabled(false);
                Player.enabled = false;
                var cc = Player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
            }
        }

        private void RestoreWorld()
        {
            for (int i = 0; i < Guards.Length; i++)
                if (Guards[i] != null) Guards[i].SetPositionAndRotation(_guardPos[i], _guardRot[i]);
            if (Player != null)
            {
                Player.transform.position = _spawnPos;
                Player.SetLook(_spawnYaw, 0f);
                var cc = Player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = true;
                Player.enabled = true;
                Player.SetInputEnabled(true);
            }
            if (Hands != null) Hands.SetInputEnabled(true);
            if (Terminal != null) Terminal.enabled = true;
        }

        private IEnumerator SayAndWait(StoryLine line, bool interrupt = false)
        {
            if (Story != null) Story.Say(line, interrupt);
            yield return new WaitForSeconds(line.Duration + 0.35f);
        }

        private IEnumerator TurnPlayerTo(Vector3 target, float seconds)
        {
            if (Player == null) yield break;
            Vector3 eye = Player.CameraPivot != null ? Player.CameraPivot.position : Player.transform.position + Vector3.up * 1.6f;
            Vector3 d = target - eye;
            float yaw1 = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch1 = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            float yaw0 = Player.transform.eulerAngles.y;
            float pitch0 = Player.CameraPivot != null ? NormalizeAngle(Player.CameraPivot.localEulerAngles.x) : 0f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Smooth(t / seconds);
                Player.SetLook(Mathf.LerpAngle(yaw0, yaw1, k), Mathf.Lerp(pitch0, pitch1, k));
                yield return null;
            }
        }

        private Vector3[] GuardSlots(Vector3 playerPos, Quaternion playerRot)
        {
            var slots = new Vector3[Guards.Length];
            Vector3 right = playerRot * Vector3.right;
            Vector3 back = playerRot * Vector3.back;
            for (int i = 0; i < slots.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                slots[i] = new Vector3(playerPos.x, 0f, playerPos.z) + right * (0.85f * side) + back * 0.35f;
            }
            return slots;
        }

        private IEnumerator MoveGuards(Vector3[] targets, float seconds)
        {
            var start = new Vector3[Guards.Length];
            for (int i = 0; i < Guards.Length; i++) if (Guards[i] != null) start[i] = Guards[i].position;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Smooth(t / seconds);
                for (int i = 0; i < Guards.Length; i++)
                {
                    if (Guards[i] == null) continue;
                    Vector3 p = Vector3.Lerp(start[i], targets[i], k);
                    // Hop down from the platform: an arc in the middle of the walk.
                    p.y = Mathf.Lerp(start[i].y, targets[i].y, k) + Mathf.Sin(k * Mathf.PI) * 0.5f + Mathf.Abs(Mathf.Sin(t * 10f)) * 0.05f;
                    Vector3 dir = targets[i] - start[i];
                    dir.y = 0f;
                    Guards[i].position = p;
                    if (dir.sqrMagnitude > 0.01f) Guards[i].rotation = Quaternion.Slerp(Guards[i].rotation, Quaternion.LookRotation(dir), 0.15f);
                }
                yield return null;
            }
        }

        private void PlaceGuards(Vector3[] targets, float k)
        {
            for (int i = 0; i < Guards.Length; i++)
            {
                if (Guards[i] == null) continue;
                Guards[i].position = Vector3.Lerp(Guards[i].position, targets[i], k);
                Guards[i].rotation = Player.transform.rotation;
            }
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private static float NormalizeAngle(float a) => a > 180f ? a - 360f : a;
    }
}
