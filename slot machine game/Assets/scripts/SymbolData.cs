using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Data for one slot symbol: its picture, how much it pays and how often it appears.
    /// Create assets with: Assets > Create > SlotGame > Symbol Data.
    /// Keeping this in a ScriptableObject means you can change payouts and odds
    /// in the Inspector without touching any code.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSymbol", menuName = "SlotGame/Symbol Data")]
    public class SymbolData : ScriptableObject
    {
        [SerializeField] private string symbolName = "Symbol";
        [SerializeField] private Sprite sprite;

        [Tooltip("Win amount = bet x this number, when all three reels show this symbol.")]
        [SerializeField, Min(1)] private int payoutMultiplier = 5;

        [Tooltip("Higher weight = appears more often. Rare, valuable symbols get a low weight.")]
        [SerializeField, Min(1)] private int weight = 5;

        public string SymbolName => symbolName;
        public Sprite Sprite => sprite;
        public int PayoutMultiplier => payoutMultiplier;
        public int Weight => weight;
    }
}
