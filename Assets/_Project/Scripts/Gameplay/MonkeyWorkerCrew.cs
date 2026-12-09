using System.Collections.Generic;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Monkey work teams (tier 6), visual only: worker monkeys walk pile → pit with a banana heap in their arms,
    /// dump it, and walk back empty. Head count follows the automation rate; the bananas they carry are a picture,
    /// the real count is moved by <see cref="AutomationDriver"/>.
    /// </summary>
    public sealed class MonkeyWorkerCrew : MonoBehaviour
    {
        [Tooltip("Worker monkey (root at the feet, faces +Z). Optional child 'Heap' with CarrierBananaVisual.")]
        public GameObject WorkerPrefab;
        [Tooltip("Local pick-up point at the pile.")]
        public Vector3 PilePoint = new Vector3(0f, 0f, 0f);
        [Tooltip("Local drop point at the pit rim.")]
        public Vector3 PitPoint = new Vector3(0f, 0f, 8f);
        public float LaneWidth = 2.4f;
        public float WalkSpeed = 2.2f;
        public float PauseTime = 0.6f;
        public int MaxWorkers = 12;
        [Tooltip("Bananas/second represented by one visible worker.")]
        public float RatePerWorker = 2500f;

        private sealed class Worker
        {
            public Transform Root, Body, HipL, HipR, ArmL, ArmR;
            public CarrierBananaVisual Heap;
            public float Lane, Phase;
        }

        private readonly List<Worker> _workers = new List<Worker>();
        private int _active;

        public int ActiveWorkers => _active;

        public void SetRate(double rate)
        {
            int n = rate <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt((float)(rate / Mathf.Max(1f, RatePerWorker))), 1, MaxWorkers);
            while (_workers.Count < n && WorkerPrefab != null) _workers.Add(Spawn(_workers.Count));
            _active = Mathf.Min(n, _workers.Count);
            for (int i = 0; i < _workers.Count; i++) _workers[i].Root.gameObject.SetActive(i < _active);
        }

        private Worker Spawn(int index)
        {
            var go = Instantiate(WorkerPrefab, transform);
            go.name = "Worker_" + index;
            var w = new Worker
            {
                Root = go.transform,
                Body = Find(go.transform, "Body"),
                HipL = Find(go.transform, "HipL"),
                HipR = Find(go.transform, "HipR"),
                ArmL = Find(go.transform, "ShoulderL"),
                ArmR = Find(go.transform, "ShoulderR"),
                Heap = go.GetComponentInChildren<CarrierBananaVisual>(true),
                // Golden-ratio spread so any head count fills the lane evenly and nobody walks in step.
                Lane = ((index * 0.618034f) % 1f - 0.5f) * LaneWidth,
                Phase = index * 0.37f,
            };
            if (w.Heap != null) w.Heap.Build();
            return w;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private void Update()
        {
            if (_active == 0) return;
            Vector3 dir = PitPoint - PilePoint;
            float length = dir.magnitude;
            if (length < 0.01f) return;
            Vector3 fwd = dir / length;
            Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;
            float walk = length / WalkSpeed;
            float cycle = 2f * (walk + PauseTime);

            for (int i = 0; i < _active; i++)
            {
                var w = _workers[i];
                float t = Mathf.Repeat(Time.time + w.Phase * cycle, cycle);
                float u;          // 0 at pile, 1 at pit
                bool toPit, walking = true;
                if (t < walk) { u = t / walk; toPit = true; }
                else if (t < walk + PauseTime) { u = 1f; toPit = true; walking = false; }
                else if (t < 2f * walk + PauseTime) { u = 1f - (t - walk - PauseTime) / walk; toPit = false; }
                else { u = 0f; toPit = false; walking = false; }

                Vector3 pos = PilePoint + dir * u + side * w.Lane;
                w.Root.localPosition = pos;
                w.Root.localRotation = Quaternion.LookRotation(toPit ? fwd : -fwd, Vector3.up);

                float stride = walking ? Mathf.Sin((Time.time + w.Phase) * WalkSpeed * 4.5f) : 0f;
                if (w.HipL != null) w.HipL.localRotation = Quaternion.Euler(stride * 32f, 0f, 0f);
                if (w.HipR != null) w.HipR.localRotation = Quaternion.Euler(-stride * 32f, 0f, 0f);
                // Carrying: both arms forward around the heap; empty: arms swing.
                bool loaded = toPit && (walking || t < walk + PauseTime * 0.5f);
                float armX = loaded ? -70f : stride * -28f;
                if (w.ArmL != null) w.ArmL.localRotation = Quaternion.Euler(armX, 0f, -12f);
                if (w.ArmR != null) w.ArmR.localRotation = Quaternion.Euler(loaded ? armX : -armX, 0f, 12f);
                if (w.Body != null) w.Body.localRotation = Quaternion.Euler(loaded ? 8f : 0f, 0f, walking ? stride * 4f : 0f);
                if (w.Heap != null) w.Heap.SetFill(loaded ? 1 : 0, 1);
            }
        }
    }
}
