using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// The game controller. Runs one spin from start to finish:
    ///   1. take the bet,
    ///   2. pick the result for every reel with RNG (BEFORE any animation),
    ///   3. spin the reels so they land on those results,
    ///   4. check the 3 visible rows for a win and pay out.
    ///
    /// Rules:
    ///   - Three of the same symbol on any of the 3 rows is a win.
    ///   - The middle row (row 0) is the golden pay line.
    ///   - The jackpot symbol (Seven) on the golden pay line is a BIG WIN / JACKPOT.
    ///   - Each winning row pays: bet x that symbol's payout multiplier.
    ///   - The golden strip is shown only on the rows that win.
    /// Because the pay line result is chosen first, the animation can never change it.
    /// </summary>
    public class SlotMachine : MonoBehaviour
    {
        [Header("Game Data")]
        [SerializeField] private SymbolData[] symbols;
        [SerializeField] private int startingBalance = 1000;

        [Header("Scene References")]
        [SerializeField] private Reel[] reels;
        [SerializeField] private UIManager uiManager;
        [SerializeField] private AudioManager audioManager;

        [Header("Lever")]
        [SerializeField] private Image leverImage;
        [SerializeField] private Sprite leverUpSprite;
        [SerializeField] private Sprite leverDownSprite;

        [Header("Win Row Highlights")]
        [Tooltip("Golden strips in this order: top, middle (pay line), bottom. Shown only on winning rows.")]
        [SerializeField] private GameObject[] rowHighlights;

        [Header("Timing (seconds)")]
        [Tooltip("Full-speed spin time of the first reel. Later reels spin longer, so they stop one after another.")]
        [SerializeField] private float firstReelSpinTime = 1.2f;
        [SerializeField] private float delayBetweenReels = 0.45f;
        [SerializeField] private float winCelebrationTime = 1.5f;
        [SerializeField] private float bigWinCelebrationTime = 3.2f;

        [Header("Side Rows (top and bottom)")]
        [Tooltip("Chance that a top or bottom row that happens to match is kept as a win (0 = side rows never win, 1 = every match pays).")]
        [SerializeField, Range(0f, 1f)] private float sideRowWinChance = 0.5f;
        [Tooltip("Top and bottom rows pay this share of the symbol's multiplier (1 = full, 0 = side rows never pay).")]
        [SerializeField, Range(0f, 1f)] private float sideRowPayoutShare = 0.5f;

        [Header("TESTING ONLY")]
        [Tooltip("When ticked, every spin lands the jackpot symbol (777) on the middle row so you can test the coin shower. UNTICK before building the final game!")]
        [SerializeField] private bool forceJackpotForTesting = false;
        [Tooltip("Prints the chosen symbols of every spin to the Console (also visible in the browser console with F12).")]
        [SerializeField] private bool logSpinResults = false;

        // Rows to check, top to bottom. Row 0 is the golden pay line (middle).
        private static readonly int[] RowsToCheck = { 1, 0, -1 };
        private const int PayLineRow = 0;

        private Wallet wallet;
        private System.Random rng;
        private bool isBusy;

        private void Start()
        {
            // Seeded from a fresh GUID and the clock, so every play session starts differently.
            rng = new System.Random(System.Guid.NewGuid().GetHashCode() ^ System.Environment.TickCount);
            LogSymbols();
            wallet = new Wallet(startingBalance);
            wallet.Changed += RefreshUI;

            foreach (Reel reel in reels)
            {
                reel.Initialize(symbols);
                reel.Stopped += audioManager.PlayReelStop; // a thud each time a reel lands
            }

            uiManager.SpinRequested += OnSpinRequested;
            uiManager.BetUpRequested += OnBetUpRequested;
            uiManager.BetDownRequested += OnBetDownRequested;
            uiManager.MaxBetRequested += OnMaxBetRequested;

            SetRowHighlights(null);
            RefreshUI();
            uiManager.SetWin(0);
            uiManager.ShowMessage("Press SPIN or pull the lever!");
        }

        /// <summary>
        /// Prints the symbols the game really loaded (weight and multiplier) and warns about a symbol
        /// that is missing or listed twice, because a duplicate makes that symbol appear more often.
        /// </summary>
        private void LogSymbols()
        {
            if (symbols == null || symbols.Length == 0)
            {
                Debug.LogError("SlotMachine: the Symbols list is empty.");
                return;
            }

            System.Text.StringBuilder text = new System.Text.StringBuilder("Symbols loaded: ");
            int totalWeight = 0;
            for (int i = 0; i < symbols.Length; i++)
            {
                if (symbols[i] == null)
                {
                    Debug.LogWarning("SlotMachine: Symbols element " + i + " is empty (None).");
                    continue;
                }

                for (int j = 0; j < i; j++)
                {
                    if (symbols[j] == symbols[i])
                    {
                        Debug.LogWarning("SlotMachine: '" + symbols[i].SymbolName + "' is in the Symbols list more than once (elements "
                                         + j + " and " + i + "). It will appear much more often. Remove the duplicate.");
                    }
                }

                totalWeight += symbols[i].Weight;
                text.Append("[" + i + "] " + symbols[i].SymbolName + " (weight " + symbols[i].Weight + ", x" + symbols[i].PayoutMultiplier + ")  ");
            }
            text.Append("| total weight " + totalWeight);
            Debug.Log(text.ToString());
        }

        private void OnSpinRequested()
        {
            if (!isBusy)
            {
                StartCoroutine(SpinRoutine());
            }
        }

        private void OnBetUpRequested()
        {
            audioManager.PlayClick();
            wallet.IncreaseBet();
        }

        private void OnBetDownRequested()
        {
            audioManager.PlayClick();
            wallet.DecreaseBet();
        }

        /// <summary>Sets the bet to the highest amount the player can currently afford.</summary>
        private void OnMaxBetRequested()
        {
            audioManager.PlayClick();
            wallet.SetMaxBet();
        }

        private IEnumerator SpinRoutine()
        {
            // 1. Take the bet.
            if (!wallet.TryPlaceBet())
            {
                uiManager.ShowMessage("Not enough balance for this bet!");
                yield break;
            }

            isBusy = true;
            uiManager.SetControlsInteractable(false);
            uiManager.SetWin(0);
            uiManager.ShowMessage("Good luck!");
            audioManager.PlayLever();
            audioManager.StartSpinLoop();

            foreach (Reel reel in reels)
            {
                reel.StopPulse();
            }
            SetRowHighlights(null);

            // 2. Decide the whole 3 x 3 result first (RNG), then 3. animate the reels towards it.
            RollGrid(out int[] top, out int[] middle, out int[] bottom);
            if (logSpinResults) LogGrid(top, middle, bottom);
            for (int i = 0; i < reels.Length; i++)
            {
                float spinTime = firstReelSpinTime + i * delayBetweenReels;
                StartCoroutine(reels[i].SpinRoutine(top[i], middle[i], bottom[i], spinTime));
            }

            // Lever goes down briefly while the reels start.
            SetLever(true);
            yield return new WaitForSeconds(0.25f);
            SetLever(false);

            while (AnyReelSpinning())
            {
                yield return null;
            }

            audioManager.StopSpinLoop();

            // 4. Check the 3 rows and pay out.
            int totalPayout = 0;
            SymbolData payLineSymbol = null;
            List<int> winningRows = new List<int>();
            List<string> winParts = new List<string>();

            foreach (int row in RowsToCheck)
            {
                if (!IsRowWinning(row, out SymbolData rowSymbol)) continue;

                // The pay line pays in full; the top and bottom rows pay a share of the multiplier.
                float share = row == PayLineRow ? 1f : sideRowPayoutShare;
                if (share <= 0f) continue;

                int rowPayout = Mathf.Max(1, Mathf.RoundToInt(wallet.CurrentBet * rowSymbol.PayoutMultiplier * share));

                winningRows.Add(row);
                totalPayout += rowPayout;
                winParts.Add(rowSymbol.SymbolName + " x" + (rowSymbol.PayoutMultiplier * share).ToString("0.#"));
                if (row == PayLineRow) payLineSymbol = rowSymbol;
            }

            if (winningRows.Count > 0)
            {
                wallet.AddWinnings(totalPayout);

                // Big win only when the jackpot symbol (the Seven) lines up on the golden pay line.
                bool isBigWin = payLineSymbol != null && payLineSymbol == GetJackpotSymbol();
                string title = isBigWin ? "JACKPOT" : "YOU WIN";

                uiManager.ShowMessage(title + "!  " + string.Join("  +  ", winParts));
                uiManager.CelebrateWin(totalPayout, isBigWin, title); // count-up, coins, popup, shake

                if (isBigWin)
                {
                    audioManager.PlayBigWin();
                }
                else
                {
                    audioManager.PlayWin();
                }

                SetRowHighlights(winningRows); // golden strip only on the winning rows

                int[] rowsToPulse = winningRows.ToArray();
                foreach (Reel reel in reels)
                {
                    reel.StartPulse(rowsToPulse);
                }

                yield return new WaitForSeconds(isBigWin ? bigWinCelebrationTime : winCelebrationTime);
            }
            else
            {
                uiManager.ShowMessage("No win. Try again!");
                audioManager.PlayLose();
            }

            // If the balance fell below the chosen bet, lower the bet. If the player is broke, restart.
            wallet.ClampBetToBalance();
            if (wallet.IsBroke)
            {
                uiManager.ShowMessage("Out of credits! Balance has been reset.");
                yield return new WaitForSeconds(1.5f);
                wallet.Reset(startingBalance);
            }

            isBusy = false;
            uiManager.SetControlsInteractable(true);
        }

        /// <summary>
        /// Decides the whole 3 x 3 result before the reels move.
        ///   - Middle row (pay line): weighted RNG, so the odds follow the symbol weights.
        ///   - Top and bottom rows: the same weighted RNG, so every symbol shows up on every row
        ///     as often as its weight says (a rare symbol stays rare everywhere).
        ///   - A top or bottom row that matches on all reels is only kept with probability
        ///     'sideRowWinChance'; otherwise one symbol is changed so it does not match.
        /// </summary>
        private void RollGrid(out int[] top, out int[] middle, out int[] bottom)
        {
            int count = reels.Length;
            top = new int[count];
            middle = new int[count];
            bottom = new int[count];

            int jackpotIndex = System.Array.IndexOf(symbols, GetJackpotSymbol());
            for (int i = 0; i < count; i++)
            {
                middle[i] = forceJackpotForTesting ? jackpotIndex : PickWeightedSymbolIndex();
                top[i] = PickWeightedSymbolIndex();
                bottom[i] = PickWeightedSymbolIndex();
            }

            BreakSideRowMatch(top, middle, bottom);
            BreakSideRowMatch(bottom, middle, top);
        }

        /// <summary>If a side row matches on every reel and was not chosen to stay a win, change one symbol.</summary>
        private void BreakSideRowMatch(int[] row, int[] middle, int[] otherSide)
        {
            if (!AllEqual(row)) return;
            if (rng.NextDouble() < sideRowWinChance) return; // this one stays a real win

            int reel = rng.Next(row.Length);
            row[reel] = PickSymbolExcept(row[reel]); // a different symbol, picked by weight
        }

        /// <summary>
        /// Random symbol index that is not in 'excluded'. If there are too few symbols to avoid them all,
        /// the later exclusions are dropped one by one (the first is the most important).
        /// </summary>
        private int PickSymbolExcept(params int[] excluded)
        {
            for (int keep = excluded.Length; keep >= 1; keep--)
            {
                List<int> options = new List<int>();
                for (int s = 0; s < symbols.Length; s++)
                {
                    bool blocked = false;
                    for (int e = 0; e < keep; e++)
                    {
                        if (excluded[e] == s) blocked = true;
                    }
                    if (!blocked) options.Add(s);
                }

                if (options.Count > 0) return PickWeighted(options);
            }
            return rng.Next(symbols.Length);
        }

        /// <summary>
        /// Checks the real odds: runs the same roll code as the game 100,000 times and prints, for every
        /// symbol, its weight, multiplier and how often it wins on the pay line and on the side rows,
        /// plus the overall win rate and return. Use it from the Inspector: click the three dots (or
        /// right-click the header) of the Slot Machine component and choose "Simulate 100000 Spins".
        /// </summary>
        [ContextMenu("Simulate 100000 Spins (see Console)")]
        private void SimulateSpins()
        {
            const int spins = 100000;
            if (rng == null) rng = new System.Random();

            bool savedForce = forceJackpotForTesting;
            forceJackpotForTesting = false; // measure the normal game, not the test mode

            int symbolCount = symbols.Length;
            int[] paylineWins = new int[symbolCount];
            int[] sideWins = new int[symbolCount];
            int winningSpins = 0;
            double returned = 0; // total paid back for a bet of 1

            for (int n = 0; n < spins; n++)
            {
                RollGrid(out int[] top, out int[] middle, out int[] bottom);
                bool anyWin = false;

                if (AllEqual(middle))
                {
                    paylineWins[middle[0]]++;
                    returned += symbols[middle[0]].PayoutMultiplier;
                    anyWin = true;
                }
                if (sideRowPayoutShare > 0f)
                {
                    if (AllEqual(top))
                    {
                        sideWins[top[0]]++;
                        returned += symbols[top[0]].PayoutMultiplier * sideRowPayoutShare;
                        anyWin = true;
                    }
                    if (AllEqual(bottom))
                    {
                        sideWins[bottom[0]]++;
                        returned += symbols[bottom[0]].PayoutMultiplier * sideRowPayoutShare;
                        anyWin = true;
                    }
                }
                if (anyWin) winningSpins++;
            }

            forceJackpotForTesting = savedForce;

            System.Text.StringBuilder report = new System.Text.StringBuilder();
            report.AppendLine("SIMULATION: " + spins + " spins, " + reels.Length + " reels");
            for (int i = 0; i < symbolCount; i++)
            {
                report.AppendLine(string.Format("  {0}: weight {1}, x{2} | pay line wins {3:0.00}% | side row wins {4:0.00}%",
                    symbols[i].SymbolName, symbols[i].Weight, symbols[i].PayoutMultiplier,
                    paylineWins[i] * 100.0 / spins, sideWins[i] * 100.0 / spins));
            }
            report.AppendLine(string.Format("  Spins with any win: {0:0.0}% (about 1 in {1:0})",
                winningSpins * 100.0 / spins, winningSpins > 0 ? (double)spins / winningSpins : 0));
            report.AppendLine(string.Format("  Return to player: {0:0.0}% (small rounding of payouts ignored)", returned * 100.0 / spins));
            Debug.Log(report.ToString());
        }

        private void LogGrid(int[] top, int[] middle, int[] bottom)
        {
            Debug.Log("Spin result  top: " + RowNames(top) + "  | pay line: " + RowNames(middle) + "  | bottom: " + RowNames(bottom));
        }

        private string RowNames(int[] row)
        {
            string text = "";
            foreach (int index in row)
            {
                text += symbols[index].SymbolName + " ";
            }
            return text.Trim();
        }

        /// <summary>Picks one of the given symbol indexes, using each symbol's weight (rare symbols stay rare).</summary>
        private int PickWeighted(List<int> options)
        {
            int total = 0;
            foreach (int option in options)
            {
                total += Mathf.Max(0, symbols[option].Weight);
            }
            if (total <= 0) return options[rng.Next(options.Count)];

            int roll = rng.Next(total);
            foreach (int option in options)
            {
                roll -= Mathf.Max(0, symbols[option].Weight);
                if (roll < 0) return option;
            }
            return options[options.Count - 1];
        }

        private static bool AllEqual(int[] values)
        {
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] != values[0]) return false;
            }
            return true;
        }

        /// <summary>
        /// Weighted random pick: a symbol with weight 5 is 5 times as likely as one with weight 1.
        /// Imagine a bag holding 'weight' tickets per symbol and drawing one ticket.
        /// </summary>
        private int PickWeightedSymbolIndex()
        {
            int totalWeight = 0;
            foreach (SymbolData symbol in symbols)
            {
                totalWeight += symbol.Weight;
            }

            int roll = rng.Next(totalWeight); // 0 .. totalWeight-1
            for (int i = 0; i < symbols.Length; i++)
            {
                roll -= symbols[i].Weight;
                if (roll < 0) return i;
            }
            return symbols.Length - 1; // not reached
        }

        /// <summary>True if every reel shows the same symbol on the given row (+1 top, 0 pay line, -1 bottom).</summary>
        private bool IsRowWinning(int row, out SymbolData symbol)
        {
            symbol = reels[0].GetSymbolAtRow(row);
            for (int i = 1; i < reels.Length; i++)
            {
                if (reels[i].GetSymbolAtRow(row) != symbol) return false;
            }
            return true;
        }

        /// <summary>Returns the symbol with the highest payout multiplier (the jackpot symbol).</summary>
        private SymbolData GetJackpotSymbol()
        {
            SymbolData top = symbols[0];
            foreach (SymbolData symbol in symbols)
            {
                if (symbol.PayoutMultiplier > top.PayoutMultiplier) top = symbol;
            }
            return top;
        }

        /// <summary>Shows the golden strip only on the given winning rows (null hides all).</summary>
        private void SetRowHighlights(List<int> rows)
        {
            if (rowHighlights == null) return;
            for (int i = 0; i < rowHighlights.Length && i < RowsToCheck.Length; i++)
            {
                if (rowHighlights[i] == null) continue;
                rowHighlights[i].SetActive(rows != null && rows.Contains(RowsToCheck[i]));
            }
        }

        private bool AnyReelSpinning()
        {
            foreach (Reel reel in reels)
            {
                if (reel.IsSpinning) return true;
            }
            return false;
        }

        private void SetLever(bool pulledDown)
        {
            if (leverImage != null)
            {
                leverImage.sprite = pulledDown ? leverDownSprite : leverUpSprite;
            }
        }

        private void RefreshUI()
        {
            uiManager.SetWallet(wallet.Balance, wallet.CurrentBet);
        }
    }
}