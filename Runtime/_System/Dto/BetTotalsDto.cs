#nullable enable
using System;
using Newtonsoft.Json;

namespace FlappyTemplate
{
    // ON_BET_TOTALS: a SHARED round's totals over every bet in it, worked out by the server. The rows in
    // MainState.BetInfos stopped adding up to the round when the server capped the bet table: everybody is sent the
    // first bets of a round, 100 by default, and a later bet goes to its own player only.
    // Example: 700 bets, 300 of them paid. BetInfos holds 100 rows, or 101 with the player's own; BetCount says 700.
    //
    // Each packet is the whole picture at that moment and replaces the one before. A value can go down as well as
    // up: while the countdown runs the server counts bets as they are charged, from the first tick on it counts the
    // bets the round holds, and the two can differ by a bet or two where one hands over to the other.
    [Serializable]
    public class BetTotalsDto
    {
        // How many bets the round holds, on the table or not.
        public int BetCount;

        // What all of them staked, in USD. A JSON number on the wire, kept as its own digits, the way the package
        // keeps every amount; parse it as a decimal to work with it.
        public string TotalBetUsd = "0";

        // How many bets have been paid something so far.
        public int WinCount;

        // What has been paid so far, in USD.
        public string TotalWinUsd = "0";

        // The biggest single win so far, in USD. "0" while nobody has won.
        public string TopWinUsd = "0";

        // Who won it: the player's name, or their id at the partner when they have no name. Null while nobody has won.
        public string? TopWinPlayer;

        // Whether the server has sent totals for the round in progress. Unity builds a blank instance of this at
        // load, so null cannot say so, and zeros cannot either: a round that nobody has bet in yet is sent no totals,
        // and neither is any round by a server older than the event. Never on the wire.
        [JsonIgnore]
        [NonSerialized]
        public bool Received;

        /// <summary>Whether these totals are the ones to show for a bet table of <paramref name="rows"/> rows, or the
        /// rows should be counted instead, as before. The rule is the web front's: the server's totals when it has
        /// sent any and it knows of at least as many bets as there are rows.
        /// Example: 700 bets and 100 rows, the totals. A demo game with 3 real bets that adds 40 made-up players to
        /// its list, the rows: the server knows nothing about those 40.</summary>
        public bool Covers(int rows) => Received && BetCount >= rows;
    }
}
