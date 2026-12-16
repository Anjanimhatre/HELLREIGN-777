using System;

namespace SlotGame
{
    /// <summary>
    /// Holds the player's balance and current bet.
    /// A plain C# class (not a MonoBehaviour): it only contains game rules,
    /// so it knows nothing about the screen. UI listens to the Changed event.
    /// </summary>
    public class Wallet
    {
        // The bet amounts the player can choose. Add or remove numbers to change the options.
        private static readonly int[] BetSteps = { 5, 10, 20, 50, 100, 200, 500 };

        private const int DefaultBetIndex = 1; // starts on 10

        private int betIndex = DefaultBetIndex;

        public int Balance { get; private set; }
        public int CurrentBet => BetSteps[betIndex];

        /// <summary>True when the player cannot afford even the smallest bet.</summary>
        public bool IsBroke => Balance < BetSteps[0];

        /// <summary>Raised whenever balance or bet changes, so the UI can refresh.</summary>
        public event Action Changed;

        public Wallet(int startingBalance)
        {
            Balance = startingBalance;
        }

        /// <summary>Takes the current bet from the balance. Returns false if the player can't afford it.</summary>
        public bool TryPlaceBet()
        {
            if (Balance < CurrentBet) return false;

            Balance -= CurrentBet;
            Changed?.Invoke();
            return true;
        }

        public void AddWinnings(int amount)
        {
            Balance += amount;
            Changed?.Invoke();
        }

        public void IncreaseBet()
        {
            betIndex = Math.Min(betIndex + 1, BetSteps.Length - 1);
            Changed?.Invoke();
        }

        public void DecreaseBet()
        {
            betIndex = Math.Max(betIndex - 1, 0);
            Changed?.Invoke();
        }

        /// <summary>Sets the bet to the highest option the player can afford.</summary>
        public void SetMaxBet()
        {
            betIndex = 0;
            for (int i = 0; i < BetSteps.Length; i++)
            {
                if (BetSteps[i] <= Balance) betIndex = i;
            }
            Changed?.Invoke();
        }

        /// <summary>Lowers the bet if the balance has dropped below it.</summary>
        public void ClampBetToBalance()
        {
            while (betIndex > 0 && BetSteps[betIndex] > Balance)
            {
                betIndex--;
            }
            Changed?.Invoke();
        }

        public void Reset(int startingBalance)
        {
            Balance = startingBalance;
            betIndex = DefaultBetIndex;
            Changed?.Invoke();
        }
    }
}
