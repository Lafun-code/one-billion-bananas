namespace BillionBananas.Gameplay
{
    /// <summary>Something the player can look at and press Interact (E) on.</summary>
    public interface IInteractable
    {
        /// <summary>HUD hint; return a cached string (no per-frame allocation).</summary>
        string Prompt { get; }
        void Interact(PlayerHands hands);
    }
}
