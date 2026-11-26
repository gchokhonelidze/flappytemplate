using System;
using System.Collections.Generic;
using System.Globalization;

namespace FlappyTemplate
{
    /// <summary>The stake and the rules it is kept to: the server's minimum, maximum and bet levels, at the coin's decimal
    /// points. Draws nothing - <see cref="UiSlotLayout"/> does.</summary>
    public class SlotBet
    {
        private readonly List<decimal> levels = new List<decimal>();
        private decimal amount;
        private decimal min;
        private decimal max;
        private int decimals = 8;
        private int count = 1;

        /// <summary>The stake changed, or what it may be.</summary>
        public event Action OnChanged;

        /// <summary>The stake, always one that may be bet. Nothing until the server has said what may be.</summary>
        public decimal Amount => amount;

        /// <summary>The stake as a BET sends it: invariant, at the coin's decimal points.</summary>
        public string Text => Ready ? Format(amount) : string.Empty;

        /// <summary>How many stakes one bet is made of: balls, lines. One in most games. The server's maximum is for the
        /// whole bet, so it is shared between them.</summary>
        public int Count
        {
            get => count;
            set
            {
                value = Math.Max(1, value);
                if (count == value)
                    return;

                count = value;
                Set(amount);
                OnChanged?.Invoke();
            }
        }

        /// <summary>What the whole bet costs.</summary>
        public decimal Total => amount * count;

        public string TotalText => Ready ? Format(Total) : string.Empty;

        /// <summary>Whether the limits are known and there is a stake.</summary>
        public bool Ready { get; private set; }

        public int Decimals => decimals;

        public IReadOnlyList<decimal> Levels => levels;

        /// <summary>The least one stake may be. Rounded up onto the coin's steps and never nothing: a minimum the coin cannot
        /// write would otherwise be floored to a bet of zero.</summary>
        public decimal Lowest
        {
            get
            {
                decimal scale = Scale();
                return Math.Max(1m / scale, Math.Ceiling(min * scale) / scale);
            }
        }

        /// <summary>The most one stake may be.</summary>
        public decimal Highest => max > 0m ? Math.Max(Lowest, Floor(max / count)) : decimal.MaxValue;

        public bool CanLower => Ready && amount > Lowest;

        public bool CanRaise => Ready && amount < Highest;

        /// <summary>Takes the limits. The stake is kept if it still may be bet, and put back inside them if not.</summary>
        /// <param name="maximum">Nothing for no maximum.</param>
        /// <param name="steps">Null or empty gives ten, a hundred, a thousand and ten thousand times the minimum.</param>
        public void Configure(decimal minimum, decimal maximum, int decimalPoints, IEnumerable<decimal> steps)
        {
            min = Math.Max(0m, minimum);
            max = Math.Max(0m, maximum);
            decimals = Math.Min(12, Math.Max(0, decimalPoints));

            levels.Clear();
            if (steps != null)
                levels.AddRange(steps);

            if (levels.Count == 0)
            {
                decimal level = Lowest;
                for (int i = 0; i < 4; i++)
                {
                    level *= 10m;
                    levels.Add(level);
                }
            }

            // Sorted, so stepping up is always towards more. A level that may not be bet is not offered.
            levels.RemoveAll(level => level < Lowest || level > Highest);
            levels.Sort();

            Ready = true;
            if (amount > 0m)
                amount = Keep(amount);
            OnChanged?.Invoke();
        }

        /// <summary>Sets the stake, kept inside the limits and on the coin's steps.</summary>
        public void Set(decimal value)
        {
            if (!Ready)
                return;

            value = Keep(value);
            if (amount == value)
                return;

            amount = value;
            OnChanged?.Invoke();
        }

        public void Halve() => Set(amount / 2m);

        public void Double() => Set(amount > Highest / 2m ? Highest : amount * 2m);

        public void ToLowest() => Set(Lowest);

        /// <summary>The most one stake could be with this balance: the maximum, or as much of it as the balance covers. Nothing
        /// when neither is known.</summary>
        public decimal HighestFor(decimal balance)
        {
            decimal most = Highest;
            if (balance > 0m)
                most = Math.Min(most, Floor(balance / count));

            return most < decimal.MaxValue ? Keep(most) : 0m;
        }

        /// <summary>Goes all in: see <see cref="HighestFor"/>. The page asks the player first.</summary>
        public void ToHighest(decimal balance)
        {
            decimal most = HighestFor(balance);
            if (most > 0m)
                Set(most);
        }

        /// <summary>The index of the nearest level above the stake, or below it. -1 when there is none.</summary>
        public int NextLevel(int direction)
        {
            if (!Ready)
                return -1;

            if (direction > 0)
                return levels.FindIndex(level => level > amount);

            return levels.FindLastIndex(level => level < amount);
        }

        public void StepLevel(int direction)
        {
            int next = NextLevel(direction);
            if (next >= 0)
                Set(levels[next]);
        }

        public string Format(decimal value) =>
            Floor(value).ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

        /// <summary>A level as short as it can be said: 0.1, 25, 1.5K. Three digits that count, for a coin worth so much that
        /// its levels start with a row of zeros.</summary>
        public static string Short(decimal value)
        {
            if (value >= 1000000m)
                return (value / 1000000m).ToString("0.##", CultureInfo.InvariantCulture) + "M";

            if (value >= 1000m)
                return (value / 1000m).ToString("0.##", CultureInfo.InvariantCulture) + "K";

            if (value >= 1m || value <= 0m)
                return value.ToString("0.##", CultureInfo.InvariantCulture);

            int places = 2;
            for (decimal probe = value; probe < 0.1m && places < 12; probe *= 10m)
                places++;

            return Math.Round(value, Math.Min(12, places + 1)).ToString("0.############", CultureInfo.InvariantCulture);
        }

        public static decimal Parse(string raw) =>
            decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : 0m;

        private decimal Keep(decimal value)
        {
            if (value > Highest)
                value = Highest;

            value = Floor(value);
            return value < Lowest ? Lowest : value;
        }

        private decimal Floor(decimal value)
        {
            decimal scale = Scale();
            return value > decimal.MaxValue / scale ? value : Math.Floor(value * scale) / scale;
        }

        private decimal Scale()
        {
            decimal scale = 1m;
            for (int i = 0; i < decimals; i++)
                scale *= 10m;
            return scale;
        }
    }
}
