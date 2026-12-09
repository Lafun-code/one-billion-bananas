using System.Collections.Generic;
using BillionBananas.Core;
using BillionBananas.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BillionBananas.EditorTools
{
    /// <summary>
    /// Single source of the upgrade tree numbers (balance table in Docs/Design/Ekonomi.md).
    /// Creates/updates Data/Upgrades/*.asset by id and assigns the catalog to every GameSession in the open scene.
    /// </summary>
    public static class UpgradeTreeData
    {
        public const string Folder = "Assets/_Project/Data/Upgrades";

        private struct Row
        {
            public string Id, Name, Desc, Requires;
            public UpgradeBranch Branch;
            public int Tier, Max, ReqLevel;
            public double Cost, Mult;
            public ValueMode Mode;
            public float Base, Per;
        }

        private static Row R(string id, UpgradeBranch branch, int tier, string name, string desc, int max, double cost,
            double mult, ValueMode mode, float baseValue, float per, string requires = null, int reqLevel = 1)
        {
            return new Row
            {
                Id = id, Branch = branch, Tier = tier, Name = name, Desc = desc, Max = max, Cost = cost, Mult = mult,
                Mode = mode, Base = baseValue, Per = per, Requires = requires, ReqLevel = reqLevel,
            };
        }

        private static readonly Row[] Rows =
        {
            // Every node has 10 levels except one-off unlocks (2026-12-09).
            // Taşıma — hands, then the vacuum (Docs/Plans/2026-12-08-vakum.md).
            R("carry", UpgradeBranch.Transport, 0, "Kucak", "Kucağına bir muz daha sığar. Kollar ağrır ama Petra memnun.", 10, 10, 1.45, ValueMode.Add, 1, 1),
            R("vacuum", UpgradeBranch.Transport, 1, "Muz Vakumu", "Yığına tut, muzları içine çeker; çukura tut, püskürtür. Petra buna 'kraliyet süpürgesi' diyor.", 1, 250, 1, ValueMode.Add, 0, 1, "carry", 2),
            R("vacuum_capacity", UpgradeBranch.Transport, 2, "Büyük Hazne", "Hazne ×1,36. Cam biraz çatlak ama tutuyor.", 10, 250, 1.75, ValueMode.Multiply, 60, 1.36f, "vacuum"),
            R("vacuum_power", UpgradeBranch.Transport, 3, "Turbo Motor", "Emme gücü ×1,36 (taban 25 muz/sn). Uğultusu muhafızları uyandırıyor.", 10, 400, 1.75, ValueMode.Multiply, 25, 1.36f, "vacuum"),
            R("vacuum_range", UpgradeBranch.Transport, 4, "Uzun Hortum", "Menzil +0,6 m. Uzaktan çek, uzaktan boşalt.", 10, 1200, 1.6, ValueMode.Add, 5, 0.6f, "vacuum_power"),

            // Köle — the body.
            R("run_speed", UpgradeBranch.Slave, 0, "Spor Ayakkabı", "Koşma hızı +0,4. Ayakkabılar bir muhafızdan 'ödünç' alındı.", 10, 40, 1.6, ValueMode.Add, 5, 0.4f),
            R("throw_power", UpgradeBranch.Slave, 1, "Kol Kası", "Fırlatma gücü ×1,08. Muz basketbolu artık bir kariyer.", 10, 30, 1.6, ValueMode.Multiply, 1, 1.08f),

            // Değer — Muz Coin per banana (every Multiply node here multiplies the price).
            R("price", UpgradeBranch.Value, 0, "Olgunlaştırma", "Muz başı ödeme ×1,17. Hazine sarı muzu sever.", 10, 80, 2.1, ValueMode.Multiply, 1, 1.17f),
            R("polish", UpgradeBranch.Value, 1, "Fiyonklu Ambalaj", "Muz başı ödeme ×1,1. Çukura giden muz bile şık olmalı.", 10, 20000, 1.75, ValueMode.Multiply, 1, 1.1f, "price", 4),
            R("royal_seal", UpgradeBranch.Value, 2, "Kraliyet Mührü", "Muz başı ödeme ×1,16. Her muza Petra'nın yüzü basılır. Neden? Sorma.", 10, 1.5e7, 2.4, ValueMode.Multiply, 1, 1.16f, "polish", 4),

            // Otomasyon — player-built belts + monkey workers (Docs/Plans/2026-12-09-buyu-kitabi-otomasyon.md).
            R("belt_speed", UpgradeBranch.Automation, 0, "Bant Yağı", "Bütün bantlar ×1,3 hızlı (taban 0,5 m/sn). Yağ muz kabuğundan, sorma.", 10, 50000, 1.8, ValueMode.Multiply, 0.5f, 1.3f),
        };

        [MenuItem("Billion Bananas/Rebuild Upgrade Tree Data")]
        public static void Rebuild()
        {
            var byId = new Dictionary<string, UpgradeDefinition>();
            foreach (var row in Rows)
            {
                string path = Folder + "/" + row.Id + ".asset";
                var def = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<UpgradeDefinition>();
                    AssetDatabase.CreateAsset(def, path);
                }
                def.Id = row.Id;
                def.DisplayName = row.Name;
                def.Description = row.Desc;
                def.Branch = row.Branch;
                def.Tier = row.Tier;
                def.MaxLevel = row.Max;
                def.BaseCost = row.Cost;
                def.CostMultiplier = row.Mult;
                def.Mode = row.Mode;
                def.BaseValue = row.Base;
                def.PerLevel = row.Per;
                def.RequiresLevel = row.ReqLevel;
                byId[row.Id] = def;
            }
            var catalog = new List<UpgradeDefinition>();
            foreach (var row in Rows)
            {
                var def = byId[row.Id];
                def.Requires = row.Requires != null ? byId[row.Requires] : null;
                EditorUtility.SetDirty(def);
                catalog.Add(def);
            }
            AssetDatabase.SaveAssets();

            foreach (var session in Object.FindObjectsByType<GameSession>(FindObjectsInactive.Include))
            {
                Undo.RecordObject(session, "Assign upgrade catalog");
                session.Catalog = catalog.ToArray();
                EditorUtility.SetDirty(session);
                EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
            }
            Debug.Log("[UpgradeTreeData] " + catalog.Count + " upgrades written.");
        }
    }
}
