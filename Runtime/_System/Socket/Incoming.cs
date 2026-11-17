using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FlappyTemplate
{
    [RequireComponent(typeof(StateManager))]
    public class Incoming : MonoBehaviour
    {
        StateManager stateManager;

        void Awake()
        {
            stateManager = GetComponent<StateManager>();
        }

        public void OnData(string msg)
        {
            // Debug.Log($"Received data: {msg}");
            try
            {
                var payload = (JObject)Utils.Parse(msg);
                var eventName = payload.Value<string>(nameof(PayloadDto.EventName));
                var data = payload[nameof(PayloadDto.Data)];
                if (string.IsNullOrEmpty(eventName) || data is null)
                {
                    // Dropping a packet used to be silent, which is how a whole missing init looked
                    // like nothing at all in the console. Anything unusable is now loud.
                    Debug.LogWarning($"Discarded payload without an event name or data: {msg}");
                    return;
                }
                // Debug.Log(msg);
                var dataJson = data.ToString(Formatting.None);
                if (eventName == nameof(EGameEvent.ON_GROUP))
                {
                    var values = data[nameof(PayloadGroupDto.Values)] as JArray;
                    if (values is null)
                    {
                        Debug.LogWarning($"Discarded {nameof(EGameEvent.ON_GROUP)} without a "
                            + $"{nameof(PayloadGroupDto.Values)} array: {msg}");
                        return;
                    }
                    foreach (var element in values.OfType<JObject>())
                    {
                        var groupEventName = element.Value<string>(
                            nameof(PayloadGroupElementDto.E)
                        );
                        var groupData = element[nameof(PayloadGroupElementDto.O)];
                        if (string.IsNullOrEmpty(groupEventName) || groupData is null)
                            continue;
                        ProcessDataEvent(groupEventName, groupData.ToString(Formatting.None));
                    }
                }
                else
                {
                    ProcessDataEvent(eventName, dataJson);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Failed to deserialize payload: {ex.Message}");
            }
        }

        private void ProcessDataEvent(string eventName, string dataJson)
        {
            try
            {
                switch (eventName)
                {
                    case nameof(EGameEvent.ON_G):
                    {
                        // The answer to a request sent through the G wrapper: { Id, E, Data }, Id being the
                        // callback id it went out with. Data is what the request came to - {} when it came to
                        // nothing, and an error's { Message } when it was refused, which arrives here as well as
                        // on ON_ERROR. See Emitter.Call.
                        var answer = (JObject)Utils.Parse(dataJson);
                        Emitter.Inst?.Answer(
                            answer.Value<string>("Id"),
                            answer["Data"] as JObject ?? new JObject()
                        );
                        break;
                    }
                    case nameof(EGameEvent.ON_ERROR):
                    {
                        // A fresh one each time: an error is one event, not a patch on the last. Patched, a
                        // Detail or a Type the new error did not carry was kept from the old one - and so was
                        // its Message, which made any later error without one clear the freespins again.
                        stateManager.MainState.Error = new ErrorDto().ApplyPatch(dataJson);
                        if (stateManager.MainState.Error.Message == "freespins_expired")
                        {
                            // Gone the same as a last one used, so it is announced the same way.
                            var currency = stateManager.MainState.FreespinInfo?.Currency ?? string.Empty;
                            stateManager.MainState.FreespinInfo = null;
                            stateManager.Events.OnFreespin?.Invoke(FreespinDto.Empty(currency));
                        }
                        stateManager.Events.OnError?.Invoke(stateManager.MainState.Error);
                        Debug.LogError($"Received error: {stateManager.MainState.Error?.Message}");
                        break;
                    }
                    case nameof(EGameEvent.ON_BALANCE):
                    {
                        stateManager.MainState.BalanceState ??= new BalanceDto();
                        stateManager.MainState.BalanceState.ApplyPatch(dataJson);
                        stateManager.Events.OnBalance?.Invoke(stateManager.MainState.BalanceState);
                        break;
                    }
                    case nameof(EGameEvent.ON_BALANCE_WIN):
                    {
                        // TODO: Handle ON_BALANCE_WIN payload. ShowWinToast
                        stateManager.MainState.BalanceState ??= new BalanceDto();
                        stateManager.MainState.BalanceState.ApplyPatch(dataJson);
                        stateManager.Events.OnBalance?.Invoke(stateManager.MainState.BalanceState);
                        break;
                    }
                    case nameof(EGameEvent.ON_SYSTEM):
                    {
                        stateManager.MainState.SystemState ??= new SystemDto();
                        stateManager.MainState.SystemState.ApplyPatch(dataJson);
                        Translator.Follow(stateManager.MainState.SystemState.Language);
                        stateManager.Events.OnSystem?.Invoke(stateManager.MainState.SystemState);
                        break;
                    }
                    case nameof(EGameEvent.ON_STATE):
                    {
                        // Debug.Log($"Received state data: {dataJson}");
                        var partialState = Utils.TryDeserialize<Dictionary<string, JToken>>(
                            dataJson
                        );
                        stateManager.MainState.GameState =
                            stateManager.MainState.GameState.MergeFull(partialState);
                        stateManager.MainState._GameState =
                            stateManager.MainState.GameState.ToGeneric();
                        stateManager.Events.OnState?.Invoke(stateManager.MainState.GameState);
                        break;
                    }
                    case nameof(EGameEvent.ON_IND_STATE):
                    {
                        var partialState = Utils.TryDeserialize<Dictionary<string, JToken>>(
                            dataJson
                        );
                        stateManager.MainState.IndState = stateManager.MainState.IndState.MergeFull(
                            partialState
                        );
                        stateManager.MainState._IndState =
                            stateManager.MainState.IndState.ToGeneric();
                        stateManager.Events.OnIndState?.Invoke(stateManager.MainState.IndState);
                        break;
                    }
                    case nameof(EGameEvent.ON_BET_INFO):
                    {
                        // A list of one-entry objects now, a single object before; ReadMap takes both.
                        var patchArray = BetInfoDto.ReadMap(dataJson);
                        if (patchArray.Count == 0)
                            return;

                        foreach (var (id, betInfoDto) in patchArray)
                        {
                            StateManager.Inst.MainState.BetInfos[id] = betInfoDto;
                            stateManager.Events.OnBetInfo?.Invoke(betInfoDto);
                        }
                        break;
                    }
                    case nameof(EGameEvent.ON_BET_INFO_PAYOUT):
                    {
                        // { id: [chunks] }, one list of winning bets per transaction.
                        var patchArray = TransactionChunks.ReadMap(dataJson);
                        foreach (var (id, chunks) in patchArray)
                        {
                            if (
                                !StateManager.Inst.MainState.BetInfos.TryGetValue(
                                    id,
                                    out var betInfo
                                )
                            )
                                continue;
                            var changed = false;
                            foreach (var chunk in chunks)
                            {
                                var bet = betInfo.Bets?.FirstOrDefault(el =>
                                    el.BetId == chunk.BetId
                                );
                                if (bet is null)
                                    continue;
                                bet.Payout = chunk.Payout;
                                bet.Win = true;
                                changed = true;
                            }
                            // Once per transaction, after all of its bets are in, not once per bet.
                            if (changed)
                                stateManager.Events.OnBetInfoPayout?.Invoke(betInfo);
                        }
                        break;
                    }
                    case nameof(EGameEvent.ON_BET_INFO_ID):
                    {
                        var betInfoById = Utils.TryDeserialize<TransactionPublic>(dataJson);
                        if (betInfoById is null)
                            return;
                        betInfoById._Custom =
                            betInfoById.Custom?.ToGeneric()
                            ?? new GenericDictionary<string, string>();
                        betInfoById._Outcome =
                            betInfoById.Outcome?.ToGeneric()
                            ?? new GenericDictionary<string, string>();
                        betInfoById._Info =
                            betInfoById.Info?.ToGeneric()
                            ?? new GenericDictionary<string, string>();
                        stateManager.MainState.BetInfoById = betInfoById;
                        stateManager.Events.OnBetInfoById?.Invoke(betInfoById);
                        break;
                    }
                    case nameof(EGameEvent.ON_BET_INFO_INCREASE):
                    {
                        var betInfoIncreaseDto = Utils.TryDeserialize<BetInfoIncreaseDto>(dataJson);
                        if (betInfoIncreaseDto is null)
                            return;
                        var id = betInfoIncreaseDto.Id.Split('-')[0];
                        if (!StateManager.Inst.MainState.BetInfos.TryGetValue(id, out var betInfo))
                            return;
                        var bet = betInfo.Bets?.FirstOrDefault(el =>
                            el.BetId == betInfoIncreaseDto.BetId
                        );
                        if (bet is null)
                            return;
                        (bet.Increases ??= new List<string>()).Add(betInfoIncreaseDto.Amount);
                        stateManager.Events.OnBetInfoIncrease?.Invoke(betInfo);
                        break;
                    }
                    case nameof(EGameEvent.ON_BET_ROLLBACK):
                    {
                        // { TransactionId, Amount, Refunded }. The bet is out of the round, so it goes from BetInfos
                        // whether or not the money is back yet - a bet still listed there would read as one in play.
                        var rollbackDto = Utils.TryDeserialize<BetRollbackDto>(dataJson);
                        if (rollbackDto is null || string.IsNullOrEmpty(rollbackDto.TransactionId))
                            return;
                        if (
                            stateManager.MainState.BetInfos.TryGetValue(
                                rollbackDto.TransactionId,
                                out var rolledBack
                            )
                        )
                        {
                            stateManager.MainState.BetInfos.Remove(rollbackDto.TransactionId);
                            rollbackDto.BetInfo = rolledBack;
                        }
                        stateManager.Events.OnBetRollback?.Invoke(rollbackDto);
                        break;
                    }
                    case nameof(EGameEvent.ON_BET_TOTALS):
                    {
                        // The whole picture each time, so it takes the place of the last one rather than being
                        // patched onto it. Arrives on its own while bets come in and as a chunk of a tick's
                        // ON_GROUP, which lands in this same switch. A server older than the event never sends it,
                        // and BetTotals.Received stays false.
                        var totals = Utils.TryDeserialize<BetTotalsDto>(dataJson);
                        if (totals is null)
                            return;
                        totals.Received = true;
                        stateManager.MainState.BetTotals = totals;
                        stateManager.Events.OnBetTotals?.Invoke(totals);
                        break;
                    }
                    case nameof(EGameEvent.ON_SEED):
                    {
                        var seedDto = Utils.TryDeserialize<SeedDto>(dataJson);
                        if (seedDto is null)
                            return;
                        stateManager.MainState.Seeds = seedDto;
                        stateManager.Events.OnSeed?.Invoke(seedDto);
                        break;
                    }
                    case nameof(EGameEvent.ON_STAT):
                    {
                        var statsDto = Utils.TryDeserialize<StatsDto>(dataJson);
                        if (statsDto is null)
                            return;
                        stateManager.MainState.Statistics = statsDto;
                        stateManager.Events.OnStatistics?.Invoke(statsDto);
                        break;
                    }
                    case nameof(EGameEvent.ON_FREESPIN):
                    {
                        var freespin = stateManager.MainState.FreespinInfo ??= new FreespinDto();
                        freespin.ApplyPatch(dataJson);
                        stateManager.MainState.FreespinInfo = freespin.Left > 0 ? freespin : null;
                        // Raised with Left 0 as well. The last one used, or a grant cancelled, used to clear the
                        // state without a word, and a counter on screen went on showing the last number it had.
                        stateManager.Events.OnFreespin?.Invoke(freespin);
                        break;
                    }
                    case nameof(EGameEvent.ON_HISTORY):
                    {
                        var arr = Utils.TryDeserialize<HistoryDto[]>(dataJson);
                        if (arr is null || arr.Length == 0)
                            return;
                        foreach (var historyDto in arr)
                        {
                            historyDto._Outcome =
                                historyDto.Outcome?.ToGeneric()
                                ?? new GenericDictionary<string, string>();
                            historyDto._Info =
                                historyDto.Info?.ToGeneric()
                                ?? new GenericDictionary<string, string>();
                            stateManager.MainState.History.Add(historyDto);
                            stateManager.Events.OnHistory?.Invoke(historyDto);
                            if (stateManager.MainState.History.Count > 15)
                            {
                                stateManager.MainState.History.RemoveAt(0);
                            }
                        }

                        break;
                    }
                    case nameof(EGameEvent.ON_GAME_HISTORY):
                    {
                        var arr = Utils.TryDeserialize<GameHistoryDto[]>(dataJson);
                        if (arr is null || arr.Length == 0)
                            return;

                        foreach (var gameHistoryDto in arr)
                        {
                            gameHistoryDto._Outcome =
                                gameHistoryDto.Outcome?.ToGeneric()
                                ?? new GenericDictionary<string, string>();
                        }

                        // Newest first, in the array's own order - the way the server sends a batch and the way
                        // the web front keeps the list. A round arriving on its own goes to the front rather
                        // than the back, so the list reads the same whether it was seeded in one go or filled
                        // in a round at a time.
                        stateManager.MainState.GameHistory.InsertRange(0, arr);

                        // The events go out the other way round, oldest first - the order the rounds were played
                        // in. A listener takes each one as the newest so far: UiHistory appends it and trims from
                        // the front. Raised newest first, a batch of 100 into a strip of 15 kept rounds 85 to 100
                        // back, last one first, and dropped the 15 it should have shown.
                        for (var i = arr.Length - 1; i >= 0; i--)
                        {
                            stateManager.Events.OnGameHistory?.Invoke(arr[i]);
                        }

                        // The oldest rounds go off the end, which is where they now are. Ninety-nine is what
                        // the web front holds on to.
                        while (stateManager.MainState.GameHistory.Count > 99)
                        {
                            stateManager.MainState.GameHistory.RemoveAt(
                                stateManager.MainState.GameHistory.Count - 1
                            );
                        }
                        break;
                    }
                    case nameof(EGameEvent.ON_GAME_HISTORY_ID):
                    {
                        // Data is null for a round the server no longer keeps - aggback holds 100 per game. It
                        // carries no id to say which round that was, so it is not answered here: the request
                        // went out through G, and its ON_G, which follows, says which one it was.
                        var dto = Utils.TryDeserialize<GameHistoryByIdDto>(dataJson);
                        if (dto is null)
                            return;

                        foreach (var (key, value) in dto.Transactions)
                        {
                            dto._Transactions[key] = value;
                        }
                        dto._Outcome =
                            dto.Outcome?.ToGeneric() ?? new GenericDictionary<string, string>();
                        stateManager.MainState.GameHistoryById = dto;
                        stateManager.Events.OnGameHistoryById?.Invoke(dto);
                        break;
                    }
                    case nameof(EGameEvent.ON_SETTING):
                    {
                        var dto = Utils.TryDeserialize<Dictionary<string, JToken>>(dataJson);
                        stateManager.MainState.Settings = stateManager.MainState.Settings.MergeFull(
                            dto
                        );
                        stateManager.MainState._Settings =
                            stateManager.MainState.Settings.ToGeneric();
                        stateManager.Events.OnSettings?.Invoke(stateManager.MainState.Settings);
                        break;
                    }
                    case nameof(EGameEvent.ON_HOWTOPLAY):
                    {
                        var dto = Utils.TryDeserialize<HowToPlayDto>(dataJson);
                        if (dto is null)
                            break;

                        // Slides are separate rows that only make a deck once sorted, and nothing promises
                        // the listing arrives in that order.
                        dto.Slides ??= new List<HowToPlaySlideDto>();
                        dto.Slides = dto.Slides.OrderBy(slide => slide.SlideNumber).ToList();
                        dto.Received = true;
                        stateManager.MainState.HowToPlay = dto;
                        stateManager.Events.OnHowToPlay?.Invoke(dto);
                        break;
                    }
                    case nameof(EGameEvent.ON_HOWTOPLAY_CONTENT):
                    {
                        var dto = Utils.TryDeserialize<HowToPlayContentDto>(dataJson);
                        if (dto is null)
                            break;

                        var slide = stateManager.MainState.HowToPlay.Slides.FirstOrDefault(s => s.Id == dto.Id);
                        if (slide is not null)
                            slide.Content = dto.Content;
                        stateManager.Events.OnHowToPlayContent?.Invoke(dto);
                        break;
                    }
                    // case nameof(EGameEvent.ON_CHAT):
                    // {
                    // 	// TODO: Handle ON_CHAT payload.
                    // 	break;
                    // }
                    case nameof(EGameEvent.ON_SHARED_DATA):
                    {
                        var dto =
                            Utils.TryDeserialize<Dictionary<string, JToken>>(dataJson)
                            ?? new Dictionary<string, JToken>();
                        stateManager.MainState.SharedData =
                            stateManager.MainState.SharedData.MergeFull(dto);
                        stateManager.MainState._SharedData =
                            stateManager.MainState.SharedData.ToGeneric();
                        stateManager.Events.OnSharedData?.Invoke(stateManager.MainState.SharedData);
                        break;
                    }
                    case nameof(EGameEvent.ON_SHARED_DATA_ALL):
                    {
                        var dto =
                            Utils.TryDeserialize<Dictionary<string, JToken>>(dataJson)
                            ?? new Dictionary<string, JToken>();
                        stateManager.MainState.SharedData = dto;
                        stateManager.MainState._SharedData =
                            stateManager.MainState.SharedData.ToGeneric();
                        stateManager.Events.OnSharedData?.Invoke(stateManager.MainState.SharedData);
                        break;
                    }
                    // case nameof(EGameEvent.ON_BATTLE_GAME_LIST):
                    // {
                    // 	// TODO: Handle ON_BATTLE_GAME_LIST payload.
                    // 	break;
                    // }
                    // case nameof(EGameEvent.ON_BATTLE_GAME_FSIDS):
                    // {
                    // 	// TODO: Handle ON_BATTLE_GAME_FSIDS payload.
                    // 	break;
                    // }
                    // case nameof(EGameEvent.ON_BATTLE_CREATE):
                    // {
                    // 	// TODO: Handle ON_BATTLE_CREATE payload.
                    // 	break;
                    // }
                    // case nameof(EGameEvent.ON_BATTLE_LIST):
                    // {
                    // 	// TODO: Handle ON_BATTLE_LIST payload.
                    // 	break;
                    // }
                    // case nameof(EGameEvent.ON_BATTLE_SCORES):
                    // {
                    // 	// TODO: Handle ON_BATTLE_SCORES payload.
                    // 	break;
                    // }
                    // case nameof(EGameEvent.ON_BATTLE):
                    // {
                    // 	// TODO: Handle ON_BATTLE payload.
                    // 	break;
                    // }
                    // case nameof(EGameEvent.ON_BATTLE_LIST_UPDATE):
                    // {
                    // 	// TODO: Handle ON_BATTLE_LIST_UPDATE payload.
                    // 	break;
                    // }
                    // case nameof(EGameEvent.ON_TICK):
                    // {
                    // 	// TODO: Handle ON_TICK payload. Battle tick
                    // 	break;
                    // }
                    // case nameof(EGameEvent.ON_TOAST):
                    // {
                    // 	// TODO: Handle ON_TOAST payload. //battle toast
                    // 	break;
                    // }
                    case nameof(EGameEvent.ON_MULTI_INIT):
                    {
                        Debug.Log($"Received multi init data: {dataJson}");
                        var dto = Utils.TryDeserialize<MultiInitDto>(dataJson);
                        if (dto is null)
                        {
                            Debug.LogError("Failed to deserialize MultiInitDto");
                            break;
                        }
                        var initPayload = (JObject)Utils.Parse(dataJson);
                        stateManager.MainState.BalanceState = dto.BalanceDto;
                        stateManager.MainState.SystemState = dto.SystemDto;
                        Translator.Follow(dto.SystemDto.Language);
                        stateManager.MultiState.MultiTurnIndex = dto.TurnIndex;
                        stateManager.MultiState.MultiChipBalance = dto.ChipBalance;
                        stateManager.MultiState.MultiLocation = dto.Location;
                        stateManager.MultiState.MultiRooms = dto.Rooms.ToArray();
                        Debug.Log(
                            $"ON_MULTI_INIT rooms count: {stateManager.MultiState.MultiRooms?.Length ?? 0}"
                        );
                        stateManager.MultiState.MultiMySeatIndex = dto.SeatIndex;
                        stateManager.MultiState.MultiTurnId = dto.TurnId;
                        if (dto.MyRoom != null)
                        {
                            stateManager.MultiState.SetMyRoom(dto.MyRoom);
                        }
                        //invoke events:
                        stateManager.Events.OnBalance?.Invoke(stateManager.MainState.BalanceState);
                        stateManager.Events.OnSystem?.Invoke(stateManager.MainState.SystemState);

                        stateManager.Events.OnMultiRoom?.Invoke();
                        stateManager.Events.OnMultiLocation?.Invoke();
                        stateManager.Events.OnMultiChipBalance?.Invoke(dto.ChipBalance);

                        break;
                    }
                    case nameof(EGameEvent.ON_MULTI_JOIN_TABLE):
                    {
                        var dto = Utils.TryDeserialize<MultiJoinTableDto>(dataJson);
                        stateManager.MultiState.MultiLocation = dto.Location;
                        stateManager.MultiState.MultiMySeatIndex = dto.SeatIndex;
                        if (dto.MyRoom != null)
                        {
                            stateManager.MultiState.SetMyRoom(dto.MyRoom);
                        }
                        stateManager.Events.OnMultiLocation?.Invoke();
                        break;
                    }
                    case nameof(EGameEvent.ON_MULTI_LEAVE_TABLE):
                    {
                        var dto = Utils.TryDeserialize<MultiLeaveTableDto>(dataJson);
                        if (dto.IPlayerId != stateManager.MainState.SystemState?.Me)
                        {
                            var seatsTaken = new GenericDictionary<int, PlayerDto>();
                            seatsTaken.AddRange(stateManager.MultiState.MultiSeatsTaken);
                            // stateManager.MultiState.MultiSeatsTaken
                            if (dto.LeftSeatId is not null)
                            {
                                seatsTaken.Remove(dto.LeftSeatId.Value);
                            }
                            stateManager.MultiState.MultiSeatsTaken = seatsTaken;
                        }
                        else
                        {
                            stateManager.MultiState.MultiPrevRoomId = dto.TableId;
                            stateManager.MultiState.MultiLocation = "LOBBY";
                            stateManager.MultiState.MultiMyRoom = null;
                            stateManager.MultiState.MultiMySeatIndex = null;
                            stateManager.MainState.GameState = null;
                            stateManager.MainState._GameState.Clear();
                            stateManager.MainState.IndState = null;
                            stateManager.MainState._IndState.Clear();
                            stateManager.MultiState.MultiDealer = null;
                            stateManager.MultiState.MultiTurn = null;
                            stateManager.MultiState.MultiSeatsTaken = new();
                            stateManager.MultiState.MultiSeatsInRound = new();
                            stateManager.MultiState.MultiRoundId = null;
                            stateManager.MultiState.MultiRunning = false;
                            stateManager.Events.OnMultiLocation?.Invoke();
                        }

                        stateManager.Events.OnMultiSeatsChanged?.Invoke();
                        break;
                    }
                    case nameof(EGameEvent.ON_MULTI_TAKE_SEAT):
                    {
                        var dto = Utils.TryDeserialize<MultiTakeSeatDto>(dataJson);
                        var iPlayerId = stateManager.MainState.SystemState?.Me;
                        int? multiMySeatIndex = null;
                        foreach (var (seatIndex, player) in dto.SeatsTaken)
                        {
                            if (player.IPlayerId == iPlayerId)
                            {
                                multiMySeatIndex = seatIndex;
                                break;
                            }
                        }
                        stateManager.MultiState.MultiSeatsTaken = dto.SeatsTaken;
                        stateManager.MultiState.MultiMySeatIndex = multiMySeatIndex;
                        stateManager.Events.OnMultiSeatsChanged?.Invoke();
                        break;
                    }
                    case nameof(EGameEvent.ON_MULTI_LEAVE_SEAT):
                    {
                        var dto = Utils.TryDeserialize<MultiLeaveSeatDto>(dataJson);
                        stateManager.MultiState.MultiSeatsTaken.Remove(dto.LeftSeatId);
                        if (dto.IPlayerId == stateManager.MainState.SystemState?.Me)
                        {
                            stateManager.MultiState.MultiMySeatIndex = null;
                        }
                        stateManager.Events.OnMultiSeatsChanged?.Invoke();
                        break;
                    }
                    case nameof(EGameEvent.ON_MULTI_TURN):
                    {
                        var dto = Utils.TryDeserialize<MultiTurnUpdateDto>(dataJson);
                        stateManager.MainState.GameState =
                            stateManager.MainState.GameState.MergeFull(dto.SPubPartial);
                        stateManager.MainState._GameState =
                            stateManager.MainState.GameState.ToGeneric();
                        stateManager.MultiState.MultiTurnIndex = dto.TurnIndex;
                        stateManager.MultiState.MultiTurnId = dto.TurnId;
                        stateManager.MultiState.MultiTurnPlayerIds = dto.TurnPlayerIds.ToHashSet();
                        stateManager.MultiState.MultiTurnPlayers = dto
                            .TurnPlayerIds.Select(id =>
                            {
                                var seatIndex =
                                    stateManager.MultiState.MultiSeatsInRound.Keys.FirstOrDefault(
                                        seatIndex =>
                                            stateManager.MultiState.MultiSeatsInRound[seatIndex].Id
                                            == id
                                    );
                                return new MultiTurnPlayerDto
                                {
                                    SeatIndex = seatIndex,
                                    Player = stateManager.MultiState.MultiSeatsInRound.TryGetValue(
                                        seatIndex,
                                        out var player
                                    )
                                        ? player
                                        : null,
                                };
                            })
                            .ToList();
                        if (dto.NextDealer != null)
                            stateManager.MultiState.MultiDealer = dto.NextDealer;
                        if (dto.NextTurn != null)
                            stateManager.MultiState.MultiTurn = dto.NextTurn;
                        if (dto.RoundEnd)
                        {
                            stateManager.MultiState.MultiRunning = false;
                            stateManager.MultiState.MultiLeftInTurn = null;
                            stateManager.MultiState.MultiSeatsInRound = new();
                            stateManager.Events.OnMultiSeatsChanged?.Invoke();
                        }
                        else
                        {
                            stateManager.MultiState.MultiRunning = true;
                        }
                        stateManager.Events.OnMultiTurn?.Invoke(dto);
                        break;
                    }
                    case nameof(EGameEvent.ON_MULTI_LEFT):
                    {
                        var dto = Utils.TryDeserialize<MultiLeftDto>(dataJson);
                        stateManager.MultiState.MultiLeftInTurn = dto;
                        stateManager.Events.OnMultiLeft?.Invoke(dto);
                        break;
                    }
                    case nameof(EGameEvent.ON_MULTI_START_ROUND):
                    {
                        var dto = Utils.TryDeserialize<MultiStartRoundDto>(dataJson);
                        stateManager.MultiState.MultiTurnIndex = dto.TurnIndex;
                        stateManager.MultiState.MultiSeatsTaken = dto.SeatsTaken;
                        stateManager.MultiState.MultiSeatsInRound = dto.SeatsInRound;
                        stateManager.MultiState.MultiRunning = true;
                        stateManager.Events.OnMultiSeatsChanged?.Invoke();
                        break;
                    }
                    case nameof(EGameEvent.ON_CHIP_BALANCE):
                    {
                        var dto = Utils.TryDeserialize<ChipBalanceDto>(dataJson);
                        stateManager.MultiState.MultiChipBalance = dto;
                        stateManager.Events.OnMultiChipBalance?.Invoke(dto);
                        break;
                    }
                    case nameof(EGameEvent.ON_CHIP_BALANCE_INGAME):
                    {
                        var dto = Utils.TryDeserialize<ChipBalanceInGameDto>(dataJson);
                        if (stateManager.MultiState.MultiChipBalance is not null)
                        {
                            stateManager.MultiState.MultiChipBalance = new ChipBalanceDto
                            {
                                Idle = stateManager.MultiState.MultiChipBalance.Idle,
                                InGame = dto.Value,
                                Total = Sum(stateManager.MultiState.MultiChipBalance.Idle, dto.Value),
                            };
                            stateManager.Events.OnMultiChipBalance?.Invoke(
                                stateManager.MultiState.MultiChipBalance
                            );
                        }

                        break;
                    }
                    case nameof(EGameEvent.ON_CHIP_BALANCE_IDLE):
                    {
                        var dto = Utils.TryDeserialize<ChipBalanceIdleDto>(dataJson);
                        if (stateManager.MultiState.MultiChipBalance is not null)
                        {
                            stateManager.MultiState.MultiChipBalance = new ChipBalanceDto
                            {
                                Idle = dto.Value,
                                InGame = stateManager.MultiState.MultiChipBalance.InGame,
                                Total = Sum(stateManager.MultiState.MultiChipBalance.InGame, dto.Value),
                            };
                            stateManager.Events.OnMultiChipBalance?.Invoke(
                                stateManager.MultiState.MultiChipBalance
                            );
                        }
                        break;
                    }
                    default:
                        Debug.Log($"Unhandled event: {eventName}");
                        break;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError(
                    $"Failed to process event {eventName}: {ex.Message}. Json: {dataJson}"
                );
            }
        }

        // Chip balances are decimal strings, so a total is worked out as numbers. Added as strings they were
        // joined instead: an idle 0.5 and an in-game 0.3 came to a total of "0.50.3".
        private static string Sum(string a, string b) =>
            (Number(a) + Number(b)).ToString(CultureInfo.InvariantCulture);

        private static decimal Number(string raw) =>
            decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : 0m;
    }
}
