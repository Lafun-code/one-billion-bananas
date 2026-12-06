using System.Collections;
using System.Collections.Generic;
using BillionBananas.Core;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BillionBananas.Tests
{
    public class PileStageTests
    {
        private readonly List<GameObject> _owned = new List<GameObject>();

        private T Make<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            _owned.Add(go);
            return go.AddComponent<T>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _owned) if (go != null) Object.Destroy(go);
            _owned.Clear();
        }

        [Test]
        public void Session_DebugNextStage_RaisesChangedAndReachedOnce()
        {
            var session = Make<GameSession>("Session");
            var changes = new List<int>();
            var reached = new List<int>();
            session.PileStageChanged += (prev, cur) => changes.Add(cur);
            session.PileStageReached += reached.Add;
            Assert.AreEqual(0, session.PileStage);

            session.RequestDebugNextPileStage();
            Assert.AreEqual(1, session.PileStage);
            Assert.AreEqual(0.0, session.Economy.Money, "debug skip gives no money");
            Assert.AreEqual(0L, session.Economy.InFlight);
            CollectionAssert.AreEqual(new[] { 1 }, changes);
            CollectionAssert.AreEqual(new[] { 1 }, reached);

            // Taking (not selling) must not change the stage.
            session.RequestTake(1000);
            Assert.AreEqual(1, session.PileStage);
            Assert.AreEqual(1, changes.Count);
        }

        [Test]
        public void Session_LastBananaThenEmpty_ReturnDoesNotCelebrateTwice()
        {
            var session = Make<GameSession>("Session");
            var reached = new List<int>();
            session.PileStageReached += reached.Add;
            while (session.PileStage < PileStages.LastBanana) session.RequestDebugNextPileStage();
            Assert.AreEqual(1L, session.Economy.PileRemaining);

            session.RequestTake(1);
            Assert.AreEqual(PileStages.Empty, session.PileStage);
            session.RequestReturn(1);
            Assert.AreEqual(PileStages.LastBanana, session.PileStage);
            session.RequestTake(1);
            Assert.AreEqual(PileStages.Empty, session.PileStage);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, reached);
        }

        [UnityTest]
        public IEnumerator Stager_ShrinksMountainAndDome_AndSettlesAtStageSize()
        {
            var session = Make<GameSession>("Session");
            var visual = Make<BananaPileVisual>("Pile");
            visual.Radius = 15f;
            visual.Height = 10f;
            visual.GridStep = 1f;
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            _owned.Add(dome.gameObject);
            dome.SetParent(visual.transform, false);
            dome.localScale = new Vector3(29f, 19.4f, 29f);
            var stager = visual.gameObject.AddComponent<BananaPileStager>();
            stager.enabled = false; // OnEnable subscribes: set references first
            stager.Session = session;
            stager.Visual = visual;
            stager.Dome = dome;
            stager.TweenDuration = 0.2f;
            stager.enabled = true;
            yield return null;
            float peak = visual.PeakHeight;
            Assert.Greater(peak, 8f);

            for (int i = 0; i < 3; i++) session.RequestDebugNextPileStage(); // → 50%
            Assert.AreEqual(3, stager.ShownStage);
            Assert.IsTrue(stager.IsTweening);
            float s = PileStages.LinearScale(3);
            Assert.AreEqual(peak * s, visual.PeakHeight, peak * s * 0.12f, "the mountain shrinks with the stage");

            yield return new WaitForSeconds(0.35f);
            Assert.IsFalse(stager.IsTweening);
            Assert.AreEqual(29f * s, dome.localScale.x, 1e-3f);
            Assert.AreEqual(19.4f * s, dome.localScale.y, 1e-3f);
            Assert.AreEqual(Vector3.one, visual.DrawScale);

            while (session.PileStage < PileStages.LastBanana) session.RequestDebugNextPileStage();
            Assert.AreEqual(1, visual.InstanceCount, "last banana: a single instance");
            Assert.IsNull(visual.Field, "last banana: no mountain");
            Assert.IsNull(visual.ColliderRoot, "last banana lies on the sand: no collider");
            Assert.IsFalse(dome.gameObject.activeSelf, "last banana lies on the sand: no mound / collider");

            session.RequestDebugNextPileStage();
            Assert.AreEqual(0, visual.InstanceCount);
            Assert.IsFalse(dome.gameObject.activeSelf, "empty pile has no dome / collider");
        }

        [UnityTest]
        public IEnumerator CameraJuice_ShakeAndFovReturnToRest()
        {
            var cam = Make<Camera>("Cam");
            var juice = cam.gameObject.AddComponent<CameraJuice>();
            float fov = cam.fieldOfView;
            yield return null;
            juice.AddTrauma(0.5f);
            juice.AddTrauma(0.6f);
            Assert.AreEqual(1f, juice.Trauma, 1e-5f, "trauma clamps at 1");
            juice.PunchFov(6f);
            yield return null;
            yield return null;
            Assert.Greater(cam.fieldOfView, fov);
            Assert.AreNotEqual(Vector3.zero, cam.transform.localPosition);

            float end = Time.realtimeSinceStartup + 1f / juice.Decay + 0.3f;
            while (!juice.AtRest && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(juice.AtRest);
            Assert.AreEqual(fov, cam.fieldOfView, 1e-4f);
            Assert.AreEqual(Vector3.zero, cam.transform.localPosition);
            Assert.AreEqual(Quaternion.identity, cam.transform.localRotation);

            juice.SetEnabled(false);
            juice.AddTrauma(1f);
            juice.PunchFov(5f);
            Assert.AreEqual(0f, juice.Trauma);
            Assert.IsTrue(juice.AtRest);
        }

        [UnityTest]
        public IEnumerator Feedback_SellAndStage_FireAudioConfettiAndShake()
        {
            var rig = TestRig.Create(4);
            try
            {
                var cam = Make<Camera>("Cam");
                var juice = cam.gameObject.AddComponent<CameraJuice>();
                var audio = Make<GameAudio>("Audio");
                var confetti = Make<ConfettiBurst>("Confetti");
                var box = Make<SellBox>("Box");
                box.Session = rig.Session;
                var stager = Make<BananaPileStager>("Stager");
                stager.enabled = false;
                stager.Session = rig.Session;
                stager.enabled = true;
                var dir = Make<FeedbackDirector>("Feedback");
                dir.enabled = false;
                dir.Session = rig.Session;
                dir.SellBox = box;
                dir.Stager = stager;
                dir.CameraJuice = juice;
                dir.Confetti = confetti;
                dir.Audio = audio;
                dir.enabled = true;
                yield return null;

                Assert.IsNotNull(audio.Coin, "placeholder clips are synthesized");
                Assert.IsNotNull(audio.WavesLoop);
                Assert.IsTrue(audio.Ambience.isPlaying);

                rig.Session.RequestTake(500);
                box.SellBulk(500);
                Assert.Greater(juice.Trauma, 0.2f);

                rig.Session.RequestDebugNextPileStage();
                yield return null;
                Assert.Greater(confetti.Confetti.particleCount, 0);
                Assert.Greater(confetti.Dust.particleCount, 0);
            }
            finally
            {
                rig.Destroy();
            }
        }
    }
}
