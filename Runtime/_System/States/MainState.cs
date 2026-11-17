#nullable enable

using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace FlappyTemplate
{
    [Serializable]
    public class MainState
    {
        public SystemDto? SystemState;
        public BalanceDto? BalanceState;
        public Dictionary<string, JToken>? GameState;
        public GenericDictionary<string, string> _GameState = new();
        public Dictionary<string, JToken>? IndState;
        public GenericDictionary<string, string> _IndState = new();
        public long ServerTime = 0;
        public ELocale Locale = ELocale.en_US;
        public ErrorDto? Error;
        public FreespinDto? FreespinInfo;
        // The bets of the round in progress, by transaction id. In a SHARED game it is emptied where the next
        // countdown begins, and it is not every bet of the round: the server sends everybody the first bets only,
        // 100 by default, and a later bet to its own player. Count the round with BetTotals, not with the rows.
        public Dictionary<string, BetInfoDto> BetInfos = new();

        // What BetInfos held for the SHARED round before this one, for whatever is still showing a bet of it when
        // the next countdown has begun - the bet sheet a player opened on the bet they have just made, for one.
        public Dictionary<string, BetInfoDto> PreviousBetInfos = new();

        // The SHARED round's totals from the server. Never null: BetTotals.Received says whether any have arrived
        // for the round in progress. Zeros until then, and back to zeros where the next countdown begins.
        public BetTotalsDto BetTotals = new();
        public TransactionPublic? BetInfoById;
        public List<HistoryDto> History = new();
        public List<GameHistoryDto> GameHistory = new();
        public GameHistoryByIdDto? GameHistoryById;
        public SeedDto? Seeds;
        public StatsDto? Statistics;
        public Dictionary<string, JToken> Settings = new();
        public GenericDictionary<string, string> _Settings = new();
        public Dictionary<string, JToken> SharedData = new();
        public GenericDictionary<string, string> _SharedData = new();
        public HowToPlayDto HowToPlay = new();
    }
}
