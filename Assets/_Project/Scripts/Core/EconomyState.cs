using System;

namespace BillionBananas.Core
{
    /// <summary>
    /// Pure game-economy state: the banana pile is a number, not objects.
    /// Invariant: PileRemaining + BananasSold + InFlight is constant (== TotalBananas for a new game).
    /// Mutated only through GameSession.Request* so it can later be server-authoritative.
    /// </summary>
    public sealed class EconomyState
    {
        public const long TotalBananas = 1_000_000_000;

        public EconomyState(long pileRemaining = TotalBananas, long sold = 0, double money = 0)
        {
            PileRemaining = Math.Max(0, pileRemaining);
            BananasSold = Math.Max(0, sold);
            InFlight = 0;
            Money = money;
        }

        public long PileRemaining { get; private set; }
        public long BananasSold { get; private set; }

        /// <summary>Taken from the pile but not yet sold (physics bananas, bucket contents).</summary>
        public long InFlight { get; private set; }

        public double Money { get; private set; }

        public bool IsComplete => PileRemaining == 0 && InFlight == 0;

        public event Action Changed;

        /// <summary>Takes up to <paramref name="requested"/> bananas; returns how many were actually taken.</summary>
        public long TakeFromPile(long requested)
        {
            if (requested <= 0 || PileRemaining == 0) return 0;
            long taken = Math.Min(requested, PileRemaining);
            PileRemaining -= taken;
            InFlight += taken;
            Changed?.Invoke();
            return taken;
        }

        public void ReturnToPile(long count)
        {
            count = Math.Min(count, InFlight);
            if (count <= 0) return;
            InFlight -= count;
            PileRemaining += count;
            Changed?.Invoke();
        }

        public void Sell(long count, double valuePerBanana)
        {
            count = Math.Min(count, InFlight);
            if (count <= 0) return;
            InFlight -= count;
            BananasSold += count;
            Money += count * valuePerBanana;
            Changed?.Invoke();
        }

        /// <summary>New run (prestige "Yeni Köle"): full pile, nothing sold, no money.</summary>
        public void Reset(long pile = TotalBananas)
        {
            PileRemaining = Math.Max(0, pile);
            BananasSold = 0;
            InFlight = 0;
            Money = 0;
            Changed?.Invoke();
        }

        /// <summary>Grants money without selling (debug / future rewards). Non-positive amounts are ignored.</summary>
        public void AddMoney(double amount)
        {
            if (amount <= 0) return;
            Money += amount;
            Changed?.Invoke();
        }

        public bool TrySpend(double cost)
        {
            if (cost < 0 || Money < cost) return false;
            Money -= cost;
            Changed?.Invoke();
            return true;
        }
    }
}
