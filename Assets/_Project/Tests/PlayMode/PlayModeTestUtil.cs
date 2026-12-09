using System.Collections.Generic;
using BillionBananas.Gameplay;
using UnityEngine;

namespace BillionBananas.Tests
{
    /// <summary>Builds scene-less test rigs: session + pool with a runtime banana template.</summary>
    internal sealed class TestRig
    {
        public GameSession Session;
        public BananaPool Pool;
        public Banana Template;
        private readonly List<GameObject> _owned = new List<GameObject>();

        public static TestRig Create(int capacity)
        {
            var rig = new TestRig();
            var sessionGo = rig.Own(new GameObject("TestSession"));
            rig.Session = sessionGo.AddComponent<GameSession>();

            var template = rig.Own(new GameObject("BananaTemplate"));
            template.SetActive(false);
            var body = template.AddComponent<Rigidbody>();
            body.mass = 0.15f;
            var col = template.AddComponent<CapsuleCollider>();
            col.direction = 0;
            col.radius = 0.04f;
            col.height = 0.22f;
            rig.Template = template.AddComponent<Banana>();
            rig.Template.Body = body;

            var poolGo = rig.Own(new GameObject("TestPool"));
            rig.Pool = poolGo.AddComponent<BananaPool>();
            rig.Pool.Prefab = rig.Template;
            rig.Pool.Capacity = capacity;
            rig.Pool.Session = rig.Session;
            return rig;
        }

        public GameObject Own(GameObject go)
        {
            _owned.Add(go);
            return go;
        }

        public void Destroy()
        {
            foreach (var go in _owned)
                if (go != null) Object.Destroy(go);
        }
    }
}
