using System;
using UnityEngine;

namespace FlappyTemplate
{
    /// <summary>Which of the auto window's options a game shows. One that is not shown does nothing, whatever it was left at,
    /// and the window is only as big as what is in it.</summary>
    [Serializable]
    public class SlotAutoOptions
    {
        [Header("Modes")]
        [Tooltip("Just a number of rounds. The one the window opens on.")]
        public bool Simple = true;

        [Tooltip("Everything below. Off leaves a game with the simple one alone.")]
        public bool Advanced = true;

        [Tooltip("The numbers the simple one offers.")]
        public int[] Rounds = { 10, 25, 50, 75, 100, 500, 1000 };

        [Header("After a round")]
        [Tooltip("The half of the window about rounds that paid less than their stake.")]
        public bool OnLoss = true;

        [Tooltip("The half about rounds that paid their stake or more.")]
        public bool OnWin = true;

        [Tooltip("Stopping after one.")]
        public bool Stop = true;

        [Tooltip("Going back to the stake auto was started with. Alone, with neither of the two below, there is nothing to go back from and it is not shown.")]
        public bool Reset = true;

        [Tooltip("Raising the stake by a percentage, as far as the maximum.")]
        public bool Increase = true;

        [Tooltip("Lowering it by one, as far as the minimum.")]
        public bool Decrease = true;

        [Tooltip("How many of them it takes. Without it, one.")]
        public bool Every = true;

        [Tooltip("Whether they have to come one after another.")]
        public bool Streak = true;

        [Header("Stop if")]
        public bool BalanceUnder = true;
        public bool BalanceOver = true;
        public bool BetOver = true;
        public bool NumberOfBets = true;

        [Header("Pace")]
        [Tooltip("Seconds between a round being over on screen and the next bet.")]
        [Range(0f, 5f)]
        public float Delay = 0.4f;

        internal bool Changes => Increase || Decrease;

        internal bool Rules => Stop || Changes;

        internal int Limits => (BalanceUnder ? 1 : 0) + (BalanceOver ? 1 : 0) + (BetOver ? 1 : 0) + (NumberOfBets ? 1 : 0);

        /// <summary>Whether there is anything to ask the player at all. With nothing, Auto starts as it is pressed.</summary>
        public bool Any => HasSimple || HasAdvanced;

        internal bool HasSimple => Simple && Rounds != null && Rounds.Length > 0;

        internal bool HasAdvanced => Advanced && ((Rules && (OnLoss || OnWin)) || Limits > 0);
    }

    /// <summary>What a round does to the stake.</summary>
    public enum ESlotAutoChange
    {
        Reset,
        Increase,
        Decrease,
    }

    /// <summary>Why auto stopped.</summary>
    public enum ESlotAutoStop
    {
        None,

        /// <summary>The player, or the game, said so.</summary>
        Asked,

        NumberOfBets,
        Loss,
        Win,
        BalanceUnder,
        BalanceOver,
        BetOver,
        InsufficientFunds,

        /// <summary>The server refused something, or the round was cancelled.</summary>
        Error,
    }

    /// <summary>What the player has chosen for one of the two outcomes.</summary>
    public class SlotAutoRule
    {
        public const decimal MostPercent = 10000m;
        public const int MostEvery = 10000;

        private decimal percent;
        private int every = 1;

        public bool Stop { get; set; }

        public ESlotAutoChange Change { get; set; }

        public decimal Percent
        {
            get => percent;
            set => percent = Math.Min(MostPercent, Math.Max(0m, value));
        }

        /// <summary>How many of them it takes.</summary>
        public int Every
        {
            get => every;
            set => every = Math.Min(MostEvery, Math.Max(1, value));
        }

        /// <summary>One after another. A round of the other kind starts the count again.</summary>
        public bool Streak { get; set; }
    }

    /// <summary>Betting by itself: what the player has chosen, and what each round does to the stake. Draws nothing and bets
    /// nothing - <see cref="UiSlotLayout"/> does.</summary>
    // The rules are the web front's: a round that pays its stake back or more is a win, every third loss is the third, the sixth
    // and the ninth, and a limit of nothing is no limit.
    public class SlotAuto
    {
        private readonly int[] total = new int[2];
        private readonly int[] streak = new int[2];

        private decimal start;
        private decimal stake;
        private decimal written;

        private decimal balanceUnder;
        private decimal balanceOver;
        private decimal betOver;
        private int numberOfBets;
        private int rounds = 10;

        public SlotAutoRule Loss { get; } = new SlotAutoRule();

        public SlotAutoRule Win { get; } = new SlotAutoRule();

        /// <summary>Whether the player is in the advanced one of the two modes.</summary>
        public bool Advanced { get; set; }

        /// <summary>How many rounds the simple one plays.</summary>
        public int Rounds
        {
            get => rounds;
            set => rounds = Math.Max(1, value);
        }

        /// <summary>The mode it is in: the one that is chosen, or the one there is.</summary>
        internal bool IsSimple => Options.HasSimple && !(Advanced && Options.HasAdvanced);

        /// <summary>The switch over the limits. Off, none of them stops anything.</summary>
        public bool StopIf { get; set; } = true;

        /// <summary>Nothing for no limit, as in the three below.</summary>
        public decimal BalanceUnder
        {
            get => balanceUnder;
            set => balanceUnder = Math.Max(0m, value);
        }

        public decimal BalanceOver
        {
            get => balanceOver;
            set => balanceOver = Math.Max(0m, value);
        }

        /// <summary>The whole bet's.</summary>
        public decimal BetOver
        {
            get => betOver;
            set => betOver = Math.Max(0m, value);
        }

        public int NumberOfBets
        {
            get => numberOfBets;
            set => numberOfBets = Math.Max(0, value);
        }

        /// <summary>Bets are being placed. A game with something to do between a bet and its win asks this, and does it.</summary>
        public bool Running { get; private set; }

        /// <summary>How many it has placed since it was started.</summary>
        public int Made { get; internal set; }

        /// <summary>How many it still will, or -1 while that is not limited.</summary>
        public int Left => Counted ? Math.Max(0, Most - Made) : -1;

        internal SlotAutoOptions Options { get; set; } = new SlotAutoOptions();

        // With one limit there is nothing to switch but it, so it has no switch over it.
        internal bool Limited => Options.Limits == 1 || StopIf;

        private bool Counted => IsSimple || (Limited && Options.HasAdvanced && Options.NumberOfBets && NumberOfBets > 0);

        private int Most => IsSimple ? Rounds : NumberOfBets;

        internal void Begin(SlotBet bet)
        {
            Running = true;
            Made = 0;
            start = stake = written = bet.Amount;
            Array.Clear(total, 0, total.Length);
            Array.Clear(streak, 0, streak.Length);
        }

        internal void End() => Running = false;

        /// <summary>The stake goes back to what the player had set: what auto made of it was auto's.</summary>
        internal void Restore(SlotBet bet) => bet.Set(start);

        /// <summary>A round is over: counts it, and does to the stake what the player chose.</summary>
        internal ESlotAutoStop Round(bool won, SlotBet bet)
        {
            int kind = won ? 1 : 0;
            total[kind]++;
            streak[kind]++;
            streak[1 - kind] = 0;

            if (IsSimple || !Options.HasAdvanced || !(won ? Options.OnWin : Options.OnLoss) || !Options.Rules)
                return ESlotAutoStop.None;

            var rule = won ? Win : Loss;
            int count = Options.Streak && rule.Streak ? streak[kind] : total[kind];
            if (count % (Options.Every ? rule.Every : 1) != 0)
                return ESlotAutoStop.None;

            if (Options.Stop && rule.Stop)
                return won ? ESlotAutoStop.Win : ESlotAutoStop.Loss;

            switch (ChangeOf(rule))
            {
                case ESlotAutoChange.Increase:
                    Move(bet, 1m + rule.Percent / 100m);
                    break;
                case ESlotAutoChange.Decrease:
                    Move(bet, Math.Max(0m, 1m - rule.Percent / 100m));
                    break;
                default:
                    if (Options.Reset)
                    {
                        bet.Set(start);
                        stake = written = bet.Amount;
                    }

                    break;
            }

            return ESlotAutoStop.None;
        }

        /// <summary>What is chosen, or the first there is when that one is not shown.</summary>
        internal ESlotAutoChange ChangeOf(SlotAutoRule rule)
        {
            if (Shown(rule.Change))
                return rule.Change;

            return Options.Reset ? ESlotAutoChange.Reset : Options.Increase ? ESlotAutoChange.Increase : ESlotAutoChange.Decrease;
        }

        internal bool Shown(ESlotAutoChange change) =>
            change == ESlotAutoChange.Reset ? Options.Reset : change == ESlotAutoChange.Increase ? Options.Increase : Options.Decrease;

        /// <summary>Why the next bet may not be placed, if it may not.</summary>
        /// <param name="balance">Null when nobody has said what it is.</param>
        internal ESlotAutoStop Check(SlotBet bet, decimal? balance)
        {
            if (Counted && Made >= Most)
                return ESlotAutoStop.NumberOfBets;

            bool limited = Limited && !IsSimple && Options.HasAdvanced;
            if (limited && balance.HasValue)
            {
                if (Options.BalanceOver && BalanceOver > 0m && balance.Value > BalanceOver)
                    return ESlotAutoStop.BalanceOver;

                if (Options.BalanceUnder && BalanceUnder > 0m && balance.Value < BalanceUnder)
                    return ESlotAutoStop.BalanceUnder;
            }

            if (limited && Options.BetOver && BetOver > 0m && bet.Total > BetOver)
                return ESlotAutoStop.BetOver;

            // Asked after the player's own limits: those are what they would rather be told.
            if (balance.HasValue && bet.Total > balance.Value)
                return ESlotAutoStop.InsufficientFunds;

            return ESlotAutoStop.None;
        }

        // Kept apart from the stake that is bet, which is cut to the coin's steps: 4% of 0.10 is less than a step, and cut each
        // time it would never be raised at all. Kept between the minimum and the maximum, so it turns round at them at once.
        private void Move(SlotBet bet, decimal factor)
        {
            if (bet.Amount != written)
                stake = bet.Amount;

            stake = factor > 1m && stake > bet.Highest / factor ? bet.Highest : stake * factor;
            stake = Math.Max(bet.Lowest, Math.Min(bet.Highest, stake));

            bet.Set(stake);
            written = bet.Amount;
        }
    }
}
