using System;
using System.Collections.Generic;
using System.Globalization;

namespace FlappyTemplate
{
    /// <summary>The player's free spins, as ON_FREESPIN tells of them, and whether they are being played. Draws nothing -
    /// <see cref="UiSlotLayout"/> does.</summary>
    // Holding free spins does not make the server play them: a BET is an ordinary bet however many there are, and only FREESPIN
    // spends one. So playing them is a mode of the page's own, off until the player turns it on and off again whenever they
    // like - which is all that skipping is.
    public class SlotFreeSpins
    {
        internal enum News
        {
            None,

            /// <summary>Spins the player has not been told of.</summary>
            Assigned,

            /// <summary>More of them, while others are being played: nothing to ask.</summary>
            More,

            /// <summary>A battle's, which are played without asking.</summary>
            Battle,

            /// <summary>There were some and there are none.</summary>
            Gone,
        }

        // The name a battle's free spins are given by the server.
        private const string BattlePrefix = "battle-";

        // Grants the player has been told of. The server says what there is on every bet and every time the connection is made
        // again, and none of that is news.
        private readonly HashSet<string> told = new HashSet<string>();

        private bool playing;

        /// <summary>How many are left.</summary>
        public int Left { get; private set; }

        /// <summary>What each is played at, in <see cref="Currency"/>.</summary>
        public decimal Amount { get; private set; }

        /// <summary>Not always the balance's: one assigned during the session is told of in dollars.</summary>
        public string Currency { get; private set; } = string.Empty;

        /// <summary>When they run out, or null if they do not.</summary>
        public DateTime? Until { get; private set; }

        /// <summary>What these have won so far.</summary>
        public decimal Won { get; internal set; }

        public bool Any => Left > 0;

        /// <summary>Whether Play spends one. Never while there are none.</summary>
        public bool Playing
        {
            get => playing && Any;
            internal set => playing = value;
        }

        internal string Id { get; private set; } = string.Empty;

        /// <summary>What each is played at, with its currency.</summary>
        public string Text => Amount.ToString("0.############", CultureInfo.InvariantCulture)
            + (Currency.Length > 0 ? " " + Currency.ToUpperInvariant() : string.Empty);

        internal News Take(FreespinDto dto)
        {
            bool had = Any;
            Left = Math.Max(0, dto.Left);

            if (!Any)
                return had ? News.Gone : News.None;

            Id = dto.Id ?? string.Empty;
            Currency = dto.Currency ?? string.Empty;
            Until = dto.ExpiresAfterMs > 0 && dto.CreatedAtMs > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(dto.CreatedAtMs + dto.ExpiresAfterMs).LocalDateTime
                : (DateTime?)null;

            decimal amount = SlotBet.Parse(dto.Amount);
            if (amount > 0m || !had)
                Amount = amount;

            if (!told.Add(Id))
                return News.None;

            if (dto.Name != null && dto.Name.StartsWith(BattlePrefix, StringComparison.Ordinal))
                return News.Battle;

            return playing ? News.More : News.Assigned;
        }

        internal void Finish()
        {
            playing = false;
            Won = 0m;
        }

        internal void Forget()
        {
            Left = 0;
            told.Clear();
            Finish();
        }
    }
}
