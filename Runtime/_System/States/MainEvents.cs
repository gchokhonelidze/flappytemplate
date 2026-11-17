#nullable enable

using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace FlappyTemplate
{
	[Serializable]
	public class MainEvents
	{
		public static MainEvents Inst { get; private set; } = null!;

		public MainEvents()
		{
			Inst = this;
		}

		public UnityEvent<SystemDto> OnSystem = new();

		public UnityEvent<int> OnSystemLeft = new();

		public UnityEvent<bool> OnSystemRunning = new();

		public UnityEvent<BalanceDto> OnBalance = new();

		public UnityEvent<ErrorDto> OnError = new();

		public UnityEvent<Dictionary<string, JToken>> OnState = new();

		public UnityEvent<Dictionary<string, JToken>> OnIndState = new();

		// Every change, including the end: Left 0 means none are left, and MainState.FreespinInfo is null by then.
		public UnityEvent<FreespinDto> OnFreespin = new();

		public UnityEvent<BetInfoDto> OnBetInfo = new();

		public UnityEvent<BetInfoDto> OnBetInfoPayout = new();

		public UnityEvent<BetInfoDto> OnBetInfoIncrease = new();

		// A bet the player took back, already gone from MainState.BetInfos. UNIVERSAL games only.
		public UnityEvent<BetRollbackDto> OnBetRollback = new();

		// The SHARED round's totals, each time the server sends them - and once where the next countdown begins,
		// with a blank one (Received false, every count 0): MainState.BetInfos has just been emptied too, so that is
		// the moment to wipe a bet table as well as its counts. Raised before OnSystemRunning(false). SHARED games only.
		public UnityEvent<BetTotalsDto> OnBetTotals = new();

		public UnityEvent<TransactionPublic> OnBetInfoById = new();

		public UnityEvent<HistoryDto> OnHistory = new();

		public UnityEvent<GameHistoryDto> OnGameHistory = new();

		public UnityEvent<GameHistoryByIdDto> OnGameHistoryById = new();

		// The id of a round asked for with Emitter.OnGameHistoryInfo that will not arrive: the server no longer
		// keeps it, or it refused the request. Nothing comes on OnGameHistoryById for it.
		public UnityEvent<string> OnGameHistoryByIdMissing = new();

		public UnityEvent<SeedDto> OnSeed = new();

		public UnityEvent<StatsDto> OnStatistics = new();

		public UnityEvent<Dictionary<string, JToken>> OnSettings = new();

		public UnityEvent<Dictionary<string, JToken>> OnSharedData = new();

		public UnityEvent<HowToPlayDto> OnHowToPlay = new();

		public UnityEvent<HowToPlayContentDto> OnHowToPlayContent = new();

		public UnityEvent OnMultiRoom = new();
		public UnityEvent OnMultiLocation = new();
		public UnityEvent OnMultiSeatsChanged = new();
		public UnityEvent<MultiTurnUpdateDto> OnMultiTurn = new();
		public UnityEvent<MultiLeftDto> OnMultiLeft = new();
		public UnityEvent<ChipBalanceDto> OnMultiChipBalance = new();
	}
}
