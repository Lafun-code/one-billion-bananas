using System.Collections;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BillionBananas.Tests
{
    public class PlayerHandsTests
    {
        private TestRig _rig;
        private PlayerHands _hands;
        private BananaPile _pile;

        [SetUp]
        public void SetUp()
        {
            _rig = TestRig.Create(10);
            var pileGo = _rig.Own(new GameObject("TestPile"));
            pileGo.transform.position = new Vector3(0f, 0f, 30f);
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(pileGo.transform, false);
            spawn.localPosition = new Vector3(0f, 2f, -5f);
            _pile = pileGo.AddComponent<BananaPile>();
            _pile.Session = _rig.Session;
            _pile.Pool = _rig.Pool;
            _pile.SpawnPoint = spawn;

            var playerGo = _rig.Own(new GameObject("TestPlayer"));
            var anchor = new GameObject("HoldAnchor").transform;
            anchor.SetParent(playerGo.transform, false);
            anchor.localPosition = new Vector3(0.2f, 1.3f, 0.6f);
            _hands = playerGo.AddComponent<PlayerHands>(); // no Actions/Cam: Update is inert
            _hands.HoldAnchor = anchor;
            _hands.Session = _rig.Session;
            _hands.Pile = _pile;
        }

        [TearDown]
        public void TearDown() => _rig.Destroy();

        [UnityTest]
        public IEnumerator HeldBananas_FollowHoldAnchor()
        {
            Assert.AreEqual(1, _hands.TakeFromPile(_pile));
            var banana = _hands.HoldAnchor.GetChild(0);
            yield return new WaitForSeconds(0.6f); // the banana flies from the pile into the hand first


            // Move every rendered frame, like a walking player (CharacterController moves the root each Update).
            for (int frame = 0; frame < 40; frame++)
            {
                _hands.transform.position += new Vector3(0.1f, 0f, -0.05f);
                yield return null;
            }
            yield return new WaitForFixedUpdate();
            yield return null;
            float distance = Vector3.Distance(banana.position, _hands.HoldAnchor.position);
            Assert.Less(distance, 0.3f,
                $"held banana at {banana.position} should be near the anchor {_hands.HoldAnchor.position}");
        }

        [UnityTest]
        public IEnumerator HeldBananas_FollowHoldAnchor_InBeachScene()
        {
            _rig.Destroy();
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Beach_Prototype");
            yield return null;
            var hands = Object.FindAnyObjectByType<PlayerHands>();
            var pile = Object.FindAnyObjectByType<BananaPile>();
            var cc = hands.GetComponent<CharacterController>();
            Assert.AreEqual(1, hands.TakeFromPile(pile));
            var banana = hands.HoldAnchor.GetChild(0);
            for (int frame = 0; frame < 40; frame++)
            {
                cc.Move(new Vector3(0.1f, 0f, -0.05f));
                yield return null;
            }
            yield return new WaitForFixedUpdate();
            yield return null;
            float distance = Vector3.Distance(banana.position, hands.HoldAnchor.position);
            Assert.Less(distance, 0.3f, $"held banana at {banana.position} should be near the anchor {hands.HoldAnchor.position}");
        }
    }
}
