using System.Collections.Generic;

namespace BillionBananas.Core
{
    /// <summary>One subtitle line. Speaker "" = narration (shown in italics).</summary>
    public struct StoryLine
    {
        public string Speaker;
        public string Text;
        public float Duration;

        public StoryLine(string speaker, string text, float duration = 3.2f)
        {
            Speaker = speaker;
            Text = text;
            Duration = duration;
        }

        public bool IsNarration => string.IsNullOrEmpty(Speaker);
    }

    /// <summary>
    /// Every story line in the game (Docs/Hikaye/Oyun Hikayesi.md "Hikâye akışı"). Pure data so it can be
    /// tested, translated and later moved to an asset.
    /// </summary>
    public static class StoryScript
    {
        public const string Petra = "Petra";
        public const string You = "Sen";
        public const string Guard = "Muhafız";

        public static StoryLine[] Intro(int legends)
        {
            if (legends <= 0)
                return new[]
                {
                    new StoryLine(Petra, "Bir milyar muz. Hepsi o çukura. Bitince özgürsün. Kral sözü!", 4.2f),
                    new StoryLine("", "Ustabaşı sana bir muz uzatıyor. Sonra bir tane daha.", 3f),
                };
            return new[]
            {
                new StoryLine("", "Bir gemi daha yanaştı. Yeni bir köle indi: sen.", 3.2f),
                new StoryLine(Petra, "Bir milyar muz. Hepsi o çukura. Bitince özgürsün. Kral sözü! …Neden herkes gülüyor?", 4.5f),
                new StoryLine("", "Duvarlarda bir yazı: \"" + legends + " köle buradan geçti.\" Efsane seni hızlandırıyor.", 4f),
            };
        }

        public static readonly StoryLine FirstPit = new StoryLine(Petra, "Bir! Kalan… çok.", 2.6f);

        /// <summary>One-time beats when the pile first reaches a stage (index = PileStages stage).</summary>
        public static StoryLine[] ForStage(int stage)
        {
            switch (stage)
            {
                case 1: return new[] { new StoryLine("", "Çukurun dibinden derinden bir \"tak-tak\" sesi geliyor.", 3f), new StoryLine(Petra, "Fena değil, tembel.") };
                case 2: return new[] { new StoryLine("", "Ufukta Petra bayraklı bir kargo gemisi beliriyor.", 3f), new StoryLine(Petra, "Ufka bakma. Ufuk seni ilgilendirmez.") };
                case 3: return new[] { new StoryLine("", "Bir köle maymun çukura düşüyor. Çığlığı uzaklaşıyor… sonra sessizlik.", 3.6f), new StoryLine(Petra, "Kaza. Çalışmaya devam.", 2.6f) };
                case 4: return new[] { new StoryLine("", "Çukurun kenarında taçlı bir kasa: \"İHRACAT MALIDIR — PETRA A.Ş.\"", 3.6f), new StoryLine(Petra, "Eski kasa. Çok eski. Bakma.") };
                case 5: return new[] { new StoryLine(Petra, "Bir milyar… NET bir milyar demiştim. Ambalaj hariç.", 3.6f), new StoryLine("", "Muhafızlar biraz daha yakında duruyor.", 2.6f) };
                case 6: return new[] { new StoryLine("", "Muhafızlardan biri sana göz kırpıyor. Diğeri kılıcını parlatıyor.", 3.4f), new StoryLine(Petra, "Neredeyse bitti. Ne heyecan. Benim için.") };
                case PileStages.LastBanana: return new[] { new StoryLine("", "Yığının tepesinde tek bir muz parlıyor. Herkes susuyor.", 3.4f), new StoryLine(Petra, "Son muz. Acele etme. Hiç acele etme.") };
                default: return new StoryLine[0];
            }
        }

        private static readonly Dictionary<string, StoryLine> UpgradeLines = new Dictionary<string, StoryLine>
        {
            { "vacuum", new StoryLine(Petra, "Bir süpürge mi? Kraliyet süpürgesi. Benim süpürgem. Sen sadece tutuyorsun.", 3.6f) },
            { "price", new StoryLine(Petra, "Olgun muz, mutlu kral. Mutlu kral, mutlu… kral.") },
            { "vacuum_power", new StoryLine(Petra, "Daha güçlü motor! Atalarımız motoru icat ettiğinde… (muhafızlar uyuyakaldı)", 4f) },
            { "polish", new StoryLine(Petra, "Fiyonk. Çukura giden muz bile şık olmalı. Neden mi? Sorma.") },
            { "conveyor", new StoryLine(Petra, "Makineler! Daha hızlı, daha… sadık.") },
            { "monkey_team", new StoryLine(Petra, "Daha çok köle, daha çok… mutluluk. Hepimiz için. Özellikle benim için.", 3.8f) },
            { "royal_seal", new StoryLine(Petra, "Her muzda yüzüm var. Doğal olarak.") },
            { "cannon", new StoryLine(Petra, "Muzları gökyüzüne mi atıyoruz? Bu… pazarlama.") },
            { "pipeline", new StoryLine(Petra, "Boru mu? Ne borusu? Ben boru görmüyorum. Sen de görmüyorsun.", 3.8f) },
            { "pipeline_valve", new StoryLine(Petra, "O vanaya dokunma. Taçlı vanalar kraliyet malıdır.") },
        };

        /// <summary>Line for an upgrade bought for the first time, if it has one.</summary>
        public static bool TryForUpgrade(string id, out StoryLine line)
        {
            if (id != null && UpgradeLines.TryGetValue(id, out line)) return true;
            line = default(StoryLine);
            return false;
        }

        public static readonly string[] PitBarks =
        {
            "Güzel.", "Devam.", "Bir tane daha. Heyecan verici.", "Hazine… yani çukur, teşekkür eder.",
            "Daha hızlı, köle.", "Muhteşem. Sıradaki.", "Bunu sayıyorum. Hepsini sayıyorum.",
        };

        public static readonly string[] IdleBarks =
        {
            "Muzlar kendini atmıyor.", "Mola mı? Mola yok.", "Sana bakıyorum, biliyorsun.", "Tembellik kraliyet hakkıdır. Senin değil.",
        };

        /// <summary>The execution, in order (FinaleDirector times the actions between them).</summary>
        public static readonly StoryLine[] FinaleOpening =
        {
            new StoryLine("", "Son muz çukura düşüyor. Boru hattının sesi duruyor.", 3f),
            new StoryLine(Petra, "Bir milyar. Tebrikler.", 2.6f),
            new StoryLine(You, "Özgürlüğüm?", 2f),
            new StoryLine(Petra, "Özgürlük mü? Sırrımı bilen kimse bu adadan çıkamaz. Muhafızlar!", 3.6f),
        };

        public static readonly StoryLine FinaleVerdict = new StoryLine(Petra, "Bir milyar birinci muz.", 2.6f);
        public const string FinaleCard = "1.000.000.000 muz. 1 köle.";
    }

    /// <summary>Statistics of the current run (shown after the finale, reset by prestige).</summary>
    public sealed class RunStats
    {
        public double Seconds;
        public double CoinsEarned;
        public long ByHand;
        public long ByMachine;
        /// <summary>Rare bananas that went into the pit (finale stats).</summary>
        public long Golden, Emerald;

        public void Reset()
        {
            Seconds = 0;
            CoinsEarned = 0;
            ByHand = 0;
            ByMachine = 0;
            Golden = 0;
            Emerald = 0;
        }

        /// <summary>"3 sa 12 dk" / "4 dk 05 sn".</summary>
        public static string Duration(double seconds)
        {
            long s = (long)System.Math.Max(0, seconds);
            long h = s / 3600, m = s / 60 % 60, sec = s % 60;
            return h > 0 ? h + " sa " + m.ToString("00") + " dk" : m + " dk " + sec.ToString("00") + " sn";
        }
    }
}
