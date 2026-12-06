using BillionBananas.Gameplay;
using BillionBananas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BillionBananas.EditorTools
{
    /// <summary>Adds / re-wires the story layer in the open scene: StoryDirector, FinaleDirector, subtitles, finale screen.</summary>
    public static class StoryWiring
    {
        [MenuItem("Billion Bananas/Wire Story Director")]
        public static void Wire()
        {
            var session = Object.FindAnyObjectByType<GameSession>();
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var hands = Object.FindAnyObjectByType<PlayerHands>();
            var terminal = Object.FindAnyObjectByType<UpgradeTerminal>();
            var audio = Object.FindAnyObjectByType<GameAudio>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var pitRoot = GameObject.Find("RoyalPit");
            var throne = GameObject.Find("RoyalThrone");
            if (session == null || player == null || canvas == null || pitRoot == null || throne == null)
            {
                Debug.LogError("[StoryWiring] scene objects missing");
                return;
            }
            SellBox pitBox = pitRoot.GetComponentInChildren<SellBox>(true);
            Transform pitCenter = pitRoot.transform.Find("PF_RoyalPit");
            CharacterIdle petra = null;
            var guards = new System.Collections.Generic.List<Transform>();
            foreach (var idle in throne.GetComponentsInChildren<CharacterIdle>(true))
            {
                if (idle.name == "Petra") petra = idle;
                else if (idle.name.StartsWith("Guard")) guards.Add(idle.transform);
            }

            var root = GameObject.Find("Story");
            if (root == null)
            {
                root = new GameObject("Story");
                Undo.RegisterCreatedObjectUndo(root, "Story root");
            }
            var story = root.GetComponent<StoryDirector>();
            if (story == null) story = Undo.AddComponent<StoryDirector>(root);
            story.Session = session;
            story.Pit = pitBox;
            story.Audio = audio;
            story.Petra = petra;
            var finale = root.GetComponent<FinaleDirector>();
            if (finale == null) finale = Undo.AddComponent<FinaleDirector>(root);
            finale.Session = session;
            finale.Story = story;
            finale.Audio = audio;
            finale.Player = player;
            finale.Hands = hands;
            finale.Terminal = terminal;
            finale.Petra = petra;
            finale.Guards = guards.ToArray();
            finale.Pit = pitCenter != null ? pitCenter : pitRoot.transform;
            EditorUtility.SetDirty(story);
            EditorUtility.SetDirty(finale);

            var subs = canvas.GetComponentInChildren<Subtitles>(true);
            if (subs == null)
            {
                var go = new GameObject("Subtitles", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(go, "Subtitles");
                go.transform.SetParent(canvas.transform, false);
                subs = go.AddComponent<Subtitles>();
            }
            subs.Story = story;
            var screen = canvas.GetComponentInChildren<FinaleScreen>(true);
            if (screen == null)
            {
                var go = new GameObject("FinaleScreen", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(go, "FinaleScreen");
                go.transform.SetParent(canvas.transform, false);
                screen = go.AddComponent<FinaleScreen>();
            }
            screen.Finale = finale;
            var hide = new System.Collections.Generic.List<GameObject>();
            foreach (var n in new[] { "CounterBg", "MoneyText", "PileText", "SoldText", "SaleText", "Crosshair", "PromptText", "HelpText" })
            {
                var t = canvas.transform.Find(n);
                if (t != null) hide.Add(t.gameObject);
            }
            screen.HideWhileRunning = hide.ToArray();
            screen.transform.SetAsLastSibling();
            EditorUtility.SetDirty(subs);
            EditorUtility.SetDirty(screen);
            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("[StoryWiring] petra=" + (petra != null) + " guards=" + guards.Count + " pit=" + (pitBox != null));
        }
    }
}
