#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FlappyTemplate
{
    [Serializable]
    public class SystemDto
    {
        public string HouseEdge = string.Empty;
        public bool Running;
        public bool IsDemo;
        public EGameType? GameType;

        [SerializeField]
        private string _GameId = string.Empty;
        private bool GameIdHasValue;
        public long? GameId
        {
            get => GameIdHasValue ? long.Parse(_GameId) : null;
            set
            {
                GameIdHasValue = value.HasValue;
                _GameId = value.HasValue ? value.Value.ToString() : string.Empty;
            }
        }

        [SerializeField]
        private string _ProviderId = string.Empty;
        private bool ProviderIdHasValue;
        public long? ProviderId
        {
            get => ProviderIdHasValue ? long.Parse(_ProviderId) : null;
            set
            {
                ProviderIdHasValue = value.HasValue;
                _ProviderId = value.HasValue ? value.Value.ToString() : string.Empty;
            }
        }
        public string? ProviderName;

        [SerializeField]
        private string _DecimalPoints = string.Empty;
        private bool DecimalPointsHasValue;
        public int? DecimalPoints
        {
            get => DecimalPointsHasValue ? int.Parse(_DecimalPoints) : null;
            set
            {
                DecimalPointsHasValue = value.HasValue;
                _DecimalPoints = value.HasValue ? value.Value.ToString() : string.Empty;
            }
        }
        public string? MinBet;
        public string? MaxBet;
        public string? DefaultBet;
        public string? MaxWin;
        public string[]? BetLevels;

        [SerializeField]
        private string _MeId = string.Empty;
        private bool MeIdHasValue;
        public long? MeId
        {
            get => MeIdHasValue ? long.Parse(_MeId) : null;
            set
            {
                MeIdHasValue = value.HasValue;
                _MeId = value.HasValue ? value.Value.ToString() : string.Empty;
            }
        }
        public string? Me; //IPlayerId

        [SerializeField]
        private string _Left = string.Empty;
        private bool LeftHasValue;
        public int? Left
        {
            get => LeftHasValue ? int.Parse(_Left) : null;
            set
            {
                LeftHasValue = value.HasValue;
                _Left = value.HasValue ? value.Value.ToString() : string.Empty;
            }
        }

        [SerializeField]
        private string _Ms = string.Empty;
        private bool MsHasValue;
        public int? Ms
        {
            get => MsHasValue ? int.Parse(_Ms) : null;
            set
            {
                MsHasValue = value.HasValue;
                _Ms = value.HasValue ? value.Value.ToString() : string.Empty;
            }
        }
        public string? Language;
        public string? ReturnUrl;
        public string? Version;
        public bool? BattleReady;

        [SerializeField]
        private string _TotalOnline = string.Empty;
        private bool TotalOnlineHasValue;
        public int? TotalOnline
        {
            get => TotalOnlineHasValue ? int.Parse(_TotalOnline) : null;
            set
            {
                TotalOnlineHasValue = value.HasValue;
                _TotalOnline = value.HasValue ? value.Value.ToString() : string.Empty;
            }
        }

        public SystemDto ApplyPatch(string json)
        {
            var patch = Utils.Deserialize<Dictionary<string, JToken>>(json);
            if (patch is null)
                return this;

            foreach (var kv in patch)
            {
                switch (kv.Key)
                {
                    case nameof(HouseEdge):
                        HouseEdge = kv.Value.GetString_Nullable()!;
                        break;
                    case nameof(Running):
                    {
                        var _running = kv.Value.GetBoolean();
                        if (Running != _running)
                        {
                            Running = _running;
                            // A SHARED round's bets end where the next countdown begins, which is this packet:
                            // { Running: false, Left: 16500, ... }. Nothing emptied BetInfos before, so a table
                            // drawn from it held every round since the game was opened. The web front empties its
                            // rows and its totals at this same moment. Done ahead of OnSystemRunning, so a listener
                            // to that already reads the new round.
                            if (!Running && GameType == EGameType.SHARED)
                                StartSharedRound();
                            StateManager.Inst.Events.OnSystemRunning?.Invoke(Running);
                        }
                        break;
                    }
                    case nameof(IsDemo):
                        IsDemo = kv.Value.GetBoolean();
                        break;
                    case nameof(GameType):
                        GameType = (EGameType)kv.Value.GetInt32();
                        break;
                    case nameof(GameId):
                        GameId = kv.Value.GetInt64();
                        break;
                    case nameof(ProviderId):
                        ProviderId = kv.Value.GetInt64();
                        break;
                    case nameof(ProviderName):
                        ProviderName = kv.Value.GetString();
                        break;
                    case nameof(DecimalPoints):
                        DecimalPoints = kv.Value.GetInt32();
                        break;
                    case nameof(MinBet):
                        MinBet = kv.Value.GetString();
                        break;
                    case nameof(MaxBet):
                        MaxBet = kv.Value.GetString();
                        break;
                    case nameof(DefaultBet):
                        DefaultBet = kv.Value.GetString();
                        break;
                    case nameof(MaxWin):
                        MaxWin = kv.Value.GetString();
                        break;
                    case nameof(BetLevels):
                        BetLevels = kv.Value is JArray levels
                            ? levels.Select(level => level.GetString() ?? string.Empty).ToArray()
                            : null;
                        break;
                    case nameof(MeId):
                        MeId = kv.Value.GetInt64();
                        break;
                    case nameof(Me):
                        Me = kv.Value.GetString();
                        break;
                    case nameof(Left):
                        Left = kv.Value.GetInt32_Nullable();
                        if (Left is not null)
                            StateManager.Inst.Events.OnSystemLeft?.Invoke(Left.Value);
                        break;
                    case nameof(Ms):
                        Ms = kv.Value.GetInt32();
                        break;
                    case nameof(Language):
                        Language = kv.Value.GetString();
                        break;
                    case nameof(ReturnUrl):
                        ReturnUrl = kv.Value.GetString();
                        break;
                    case nameof(Version):
                        Version = kv.Value.GetString();
                        break;
                    case nameof(BattleReady):
                        BattleReady = kv.Value.GetBoolean();
                        break;
                    case nameof(TotalOnline):
                        TotalOnline = kv.Value.GetInt32_Nullable();
                        break;
                    default:
                        // Ignore unknown fields.
                        break;
                }
            }
            return this;
        }

        // Empties what belongs to the round that has ended: its bet rows, kept one round longer as
        // PreviousBetInfos, and its totals. OnBetTotals is raised with the blank totals whether or not the server
        // sent any, so it also says the rows are gone. BetInfos is emptied rather than replaced, so a game holding
        // on to the dictionary still holds the right one.
        private static void StartSharedRound()
        {
            var manager = StateManager.Inst;
            var state = manager.MainState;
            state.PreviousBetInfos = new Dictionary<string, BetInfoDto>(state.BetInfos);
            state.BetInfos.Clear();
            state.BetTotals = new BetTotalsDto();
            manager.Events.OnBetTotals?.Invoke(state.BetTotals);
        }
    }
}
