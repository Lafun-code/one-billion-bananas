using System;

namespace BillionBananas.Gameplay
{
    /// <summary>A tool that carries bananas as a number (bucket, wheelbarrow). The HUD shows the held one.</summary>
    public interface ICarrier
    {
        /// <summary>HUD label, e.g. "Kova".</summary>
        string Label { get; }
        long Count { get; }
        long Capacity { get; }
        event Action Changed;
    }
}
