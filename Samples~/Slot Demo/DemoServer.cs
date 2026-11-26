using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FlappyTemplate;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Plays the server for DemoScene, so the template can be tried without a token or a connection.
//
// Everything it says goes through Incoming.OnData as the same json the real socket delivers, so what the windows
// and the history strips do here is what they do in a game. The scene has no Socket on purpose: without one there
// is no Emitter, and the windows raise their request events instead of sending anything. DemoScene passes those on.
//
// The game is a roll from 0 to 99.99 that wins above 50.49 and pays 2. The numbers are plain random ones - they are
// not derived from the seeds, so nothing here can be verified.
[DefaultExecutionOrder(-9000)]
public class DemoServer : MonoBehaviour
{
	private const string Me = "demo-player";
	private const string Currency = "usd";
	private const double Threshold = 50.49;
	private const decimal WinPayout = 2m;
	private const decimal FreeAmount = 0.5m;

	[SerializeField]
	private Incoming incoming;

	[Tooltip("Seconds before an answer arrives, so the windows can be seen on their loaders.")]
	[SerializeField]
	private float latency = 0.5f;

	[SerializeField]
	private string returnUrl = "https://example.com/";

	private readonly Dictionary<string, JObject> bets = new Dictionary<string, JObject>();
	private readonly Dictionary<string, JObject> rounds = new Dictionary<string, JObject>();
	private readonly Stats current = new Stats();
	private readonly Stats overall = new Stats();

	private decimal balance;
	private int nonce;
	private int made;
	private int language;
	private string serverSeed;
	private string clientSeed;
	private string previousServerSeed;
	private string previousClientSeed;
	private int previousBets;
	private int freeLeft;
	private int grants;

	public bool HasReturnUrl { get; private set; }

	public bool HasSlides { get; private set; }

	private class Stats
	{
		public int Bets;
		public int Wins;
		public decimal Wager;
		public decimal WagerWon;
		public decimal Won;

		public void Clear()
		{
			Bets = 0;
			Wins = 0;
			Wager = 0m;
			WagerWon = 0m;
			Won = 0m;
		}

		public void Add(decimal amount, decimal win)
		{
			Bets++;
			Wager += amount;
			Won += win;
			if (win <= 0m)
				return;

			Wins++;
			WagerWon += amount;
		}

		public JObject ToJson() => new JObject
		{
			["BetCount"] = Bets,
			["WinCount"] = Wins,
			["LoseCount"] = Bets - Wins,
			["Wager"] = Text(Wager),
			["WagerWon"] = Text(WagerWon),
			["WagerLost"] = Text(Wager - WagerWon),
			["GrossWin"] = Text(Won),
			["NetProfit"] = Text(Won - Wager),
			["Payouts"] = Text(Wins),
			["Luck"] = Text(Bets > 0 ? Math.Round(Wins / (Bets * 0.495m), 2) : 0m),
		};
	}

	void Awake()
	{
		// The editor keeps statics between plays here (domain reload is off), so an Emitter left by a scene that was
		// really connected would still be found, and the windows would send to a socket that has gone.
		typeof(Emitter).GetProperty(nameof(Emitter.Inst))?.GetSetMethod(true)?.Invoke(null, new object[] { null });
	}

	IEnumerator Start()
	{
		// A connection takes longer than a frame, so everything in the scene is listening by the time it answers.
		yield return null;

		// Set here rather than where they are declared, for the same reason as in Awake.
		bets.Clear();
		rounds.Clear();
		current.Clear();
		overall.Clear();
		balance = 1000m;
		nonce = 0;
		made = 0;
		language = 0;
		serverSeed = Hex(16);
		clientSeed = Hex(4);
		previousServerSeed = null;
		previousClientSeed = null;
		previousBets = 0;
		freeLeft = 0;
		grants = 0;
		HasReturnUrl = true;
		HasSlides = true;

		var state = StateManager.Inst.MainState;
		state.History.Clear();
		state.GameHistory.Clear();
		state.BetInfoById = null;
		state.GameHistoryById = null;

		// What a fresh connection gets: one group with everything in it.
		Group(
			("ON_SYSTEM", SystemInfo()),
			("ON_BALANCE", Balance()),
			("ON_SETTING", new JObject
			{
				["keyboard"] = "1",
				["sound"] = "1",
				["music"] = "1",
				["soundvolume"] = "50",
				["musicvolume"] = "50",
			}),
			("ON_HOWTOPLAY", Slides()),
			("ON_SEED", Seeds()),
			("ON_STAT", Statistics())
		);

		for (int i = 0; i < 5; i++)
		{
			Roll(1m, null);
			PlayRound();
		}
	}

	// ------------------------------------------------------------------ what the player does

	/// <summary>One bet. Null leaves the result to chance; true and false force it, which a real server never
	/// would.</summary>
	public void Roll(decimal amount, bool? win)
	{
		if (amount <= 0m || amount > balance)
		{
			Fail("insufficient_funds");
			return;
		}

		Settle(amount, amount, win);
	}

	/// <summary>FREESPIN: one of the spins the casino gave, at no cost.</summary>
	public void FreeSpin()
	{
		if (freeLeft <= 0)
		{
			Fail("freespins_expired");
			return;
		}

		freeLeft--;
		Settle(FreeAmount, 0m, null);
	}

	private void Settle(decimal amount, decimal cost, bool? win)
	{
		double number = Number(win);
		bool won = number > Threshold;
		decimal payout = won ? WinPayout : 0m;
		decimal paid = amount * payout;

		balance += paid - cost;
		nonce++;
		current.Add(amount, paid);
		overall.Add(amount, paid);

		var id = NewId();
		var outcome = Outcome(number);
		var bet = Transaction(id, Me, "You", amount, payout, outcome, 0);
		bets[id] = bet;

		Group(
			("ON_BALANCE", Balance()),
			("ON_FREESPIN", FreeSpins()),
			("ON_HISTORY", new JArray(new JObject
			{
				["Id"] = id,
				["IPlayerId"] = Me,
				["IPlayerName"] = "You",
				["GameName"] = "Demo roll",
				["BetAmount"] = Text(amount),
				["WinAmount"] = Text(paid),
				["Currency"] = Currency,
				["RateUsd"] = "1",
				["N"] = nonce,
				["Outcome"] = outcome,
				["CreatedAt"] = bet["CreatedAt"],
			})),
			("ON_STAT", Statistics()),
			("ON_SEED", Seeds())
		);
	}

	/// <summary>One round of a shared game, with a few made-up players on it.</summary>
	public void PlayRound()
	{
		double number = Number(null);
		bool won = number > Threshold;
		var outcome = Outcome(number);
		var id = NewId();

		decimal totalBet = 0m;
		decimal totalWin = 0m;
		int count = UnityEngine.Random.Range(2, 6);
		var transactions = new JObject();

		for (int i = 0; i < count; i++)
		{
			// Half of them bet the other way, so a round is never all winners or all losers.
			bool over = i % 2 == 0;
			decimal amount = UnityEngine.Random.Range(1, 20);
			decimal payout = over == won ? WinPayout : 0m;
			var name = "Player " + (i + 1).ToString(CultureInfo.InvariantCulture);
			var betId = NewId();

			totalBet += amount;
			totalWin += amount * payout;
			bets[betId] = Transaction(betId, name, name, amount, payout, outcome, 1);

			transactions[betId] = new JObject
			{
				["PlayerId"] = name,
				["PlayerName"] = name,
				["Nonce"] = i + 1,
				["Currency"] = Currency,
				["DecimalPoints"] = 2,
				["RateUsd"] = "1",
				["BetMs"] = Now(),
				["TotalBetUsd"] = Text(amount),
				["TotalProfitUsd"] = Text(amount * payout - amount),
				["Bets"] = new JArray(new JObject
				{
					["BetId"] = over ? "over" : "under",
					["Amount"] = Text(amount),
					["Payout"] = Text(payout),
					["Win"] = payout > 0m,
				}),
			};
		}

		var summary = new JObject
		{
			["Id"] = id,
			["TotalBetCount"] = count,
			["TotalBetAmountUsd"] = Text(totalBet),
			["TotalWinAmountUsd"] = Text(totalWin),
			["Outcome"] = outcome,
		};

		var full = (JObject)summary.DeepClone();
		var seed = Hex(16);
		full["Transactions"] = transactions;
		full["HouseEdge"] = "1";
		full["ServerSeed"] = seed;
		full["ServerSeedSha512"] = Sha512(seed);
		full["ClientSalt"] = Hex(4);
		rounds[id] = full;

		Send("ON_GAME_HISTORY", new JArray(summary));
	}

	/// <summary>BET_INFO: the whole of one bet, after the latency.</summary>
	public void AskBet(string id) => StartCoroutine(Later(() =>
	{
		if (!bets.TryGetValue(id ?? string.Empty, out var bet))
			return;

		// A seed still in play is not given out, so a bet reads Hidden until the pair has been changed.
		var answer = (JObject)bet.DeepClone();
		if (answer.Value<string>("ServerSeed") == serverSeed)
			answer["ServerSeed"] = null;

		Send("ON_BET_INFO_ID", answer);
	}));

	/// <summary>GAME_HISTORY_INFO: a round with everybody who bet on it, after the latency.</summary>
	public void AskRound(string id) => StartCoroutine(Later(() =>
	{
		if (rounds.TryGetValue(id ?? string.Empty, out var round))
			Send("ON_GAME_HISTORY_ID", round);
	}));

	/// <summary>STAT_RESET.</summary>
	public void ResetStatistics() => StartCoroutine(Later(() =>
	{
		current.Clear();
		Send("ON_STAT", Statistics());
	}));

	/// <summary>RANDOMIZE: a new pair, which gives out the server seed of the old one.</summary>
	public void Randomize() => StartCoroutine(Later(() => ChangeSeeds(Hex(16), Hex(4))));

	/// <summary>RANDOMIZE_CLIENTSALT_ONLY.</summary>
	public void ChangeClientSeed(string salt) => StartCoroutine(Later(() =>
	{
		clientSeed = string.IsNullOrEmpty(salt) ? Hex(4) : salt;
		nonce = 0;
		Send("ON_SEED", Seeds());
	}));

	// ------------------------------------------------------------------ what the operator and the server do

	/// <summary>Takes the return address away and gives it back: the navbar's Home button comes and goes with
	/// it.</summary>
	public void ToggleReturnUrl()
	{
		HasReturnUrl = !HasReturnUrl;
		Send("ON_SYSTEM", new JObject { ["ReturnUrl"] = HasReturnUrl ? returnUrl : string.Empty });
	}

	/// <summary>A game with slides and one without: the navbar's "?" comes and goes with it.</summary>
	public void ToggleSlides()
	{
		HasSlides = !HasSlides;
		Send("ON_HOWTOPLAY", Slides());
	}

	/// <summary>The next of the package's languages, as the server would name it.</summary>
	public string NextLanguage()
	{
		var all = Enum.GetNames(typeof(ELocale));
		language = (language + 1) % all.Length;
		Send("ON_SYSTEM", new JObject { ["Language"] = all[language] });
		return all[language];
	}

	/// <summary>The casino gives the player free spins, as it does while they are playing. They run out in a week.</summary>
	public void GrantFreeSpins(int count)
	{
		grants++;
		freeLeft += count;
		Send("ON_FREESPIN", FreeSpins());
	}

	/// <summary>The casino takes them back.</summary>
	public void CancelFreeSpins()
	{
		freeLeft = 0;
		Send("ON_FREESPIN", new JObject { ["Left"] = 0 });
	}

	public void Fail(string message) => Send("ON_ERROR", new JObject { ["Message"] = message });

	// ------------------------------------------------------------------ the packets

	private JObject SystemInfo() => new JObject
	{
		["HouseEdge"] = "1",
		["Running"] = false,
		["IsDemo"] = true,
		["GameType"] = (int)EGameType.SINGLE,
		["DecimalPoints"] = 2,
		["MinBet"] = "0.1",
		["MaxBet"] = "100",
		["DefaultBet"] = "1",
		["BetLevels"] = new JArray("0.5", "1", "2", "5", "10", "25", "50"),
		["Me"] = Me,
		["Language"] = nameof(ELocale.en_US),
		["ReturnUrl"] = returnUrl,
	};

	private JObject Balance() => new JObject
	{
		["Currency"] = Currency,
		["Balance"] = Text(balance),
		["RateUsd"] = "1",
	};

	private JObject FreeSpins() => new JObject
	{
		["Id"] = freeLeft > 0 ? "grant-" + grants.ToString(CultureInfo.InvariantCulture) : string.Empty,
		["GameId"] = 0,
		["Left"] = freeLeft,
		["BetId"] = "default",
		["Amount"] = freeLeft > 0 ? Text(FreeAmount) : "0",
		["Currency"] = Currency,
		["Name"] = null,
		["Quantity"] = freeLeft,
		["CreatedAtMs"] = Now(),
		["ExpiresAfterMs"] = freeLeft > 0 ? 7L * 24 * 3600 * 1000 : 0,
	};

	private JObject Statistics() => new JObject
	{
		["Current"] = current.ToJson(),
		["Overall"] = overall.ToJson(),
	};

	private JObject Seeds() => new JObject
	{
		["ClientSalt"] = clientSeed,
		["Nonce"] = nonce,
		["ServerSeedSha512"] = Sha512(serverSeed),
		["PrevServerSeed"] = previousServerSeed,
		["PrevClientSalt"] = previousClientSeed,
		["TotalBetsMade"] = previousBets,
	};

	private JObject Slides()
	{
		var slides = new JArray();
		if (HasSlides)
		{
			slides.Add(Slide(1, "Roll", "Press Roll. The number is between 0 and 99.99."));
			slides.Add(Slide(2, "Win", "Above 50.49 wins and pays 2."));
		}

		return new JObject { ["Slides"] = slides };
	}

	private static JObject Slide(int number, string title, string preview) => new JObject
	{
		["Id"] = number,
		["SlideNumber"] = number,
		["Title"] = title,
		["Preview"] = preview,
		["IsHtml"] = false,
		["HasContent"] = false,
	};

	// The keys MyHistoryElement and SampleBetResult read, so those work in this scene as well.
	private static JObject Outcome(double number) => new JObject
	{
		["Outcome"] = number,
		["Win"] = number > Threshold,
		["Over"] = true,
	};

	private JObject Transaction(
		string id,
		string player,
		string playerName,
		decimal amount,
		decimal payout,
		JObject outcome,
		int gameType
	) => new JObject
	{
		["Id"] = id,
		["BetAmount"] = Text(amount),
		["WinAmount"] = Text(amount * payout),
		["Payout"] = Text(payout),
		["Win"] = payout > 0m,
		["Currency"] = Currency,
		["DecimalPoints"] = 2,
		["GameName"] = "Demo roll",
		["IPlayerId"] = player,
		["IPlayerName"] = playerName,
		["Nonce"] = nonce.ToString(CultureInfo.InvariantCulture),
		["ClientSalt"] = clientSeed,
		["ServerSeed"] = serverSeed,
		["ServerSeedSha512"] = Sha512(serverSeed),
		["Outcome"] = outcome,
		["GameType"] = gameType,
		["Finished"] = true,
		["HouseEdge"] = "1",
		["CreatedAt"] = Now(),
	};

	private void ChangeSeeds(string server, string client)
	{
		previousServerSeed = serverSeed;
		previousClientSeed = clientSeed;
		previousBets = nonce;
		serverSeed = server;
		clientSeed = client;
		nonce = 0;
		Send("ON_SEED", Seeds());
	}

	private void Send(string name, JToken data) =>
		incoming.OnData(new JObject { ["EventName"] = name, ["Data"] = data }.ToString());

	private void Group(params (string Name, JToken Data)[] events)
	{
		var values = new JArray();
		foreach (var (name, data) in events)
			values.Add(new JObject { ["E"] = name, ["O"] = data });

		Send("ON_GROUP", new JObject { ["Values"] = values });
	}

	private IEnumerator Later(Action action)
	{
		yield return new WaitForSecondsRealtime(latency);
		action();
	}

	// ------------------------------------------------------------------ small change

	private static double Number(bool? win)
	{
		int hundredths = win switch
		{
			true => UnityEngine.Random.Range(5050, 10000),
			false => UnityEngine.Random.Range(0, 5050),
			_ => UnityEngine.Random.Range(0, 10000),
		};
		return hundredths / 100.0;
	}

	private string NewId()
	{
		made++;
		return Hex(8) + made.ToString("x4", CultureInfo.InvariantCulture);
	}

	private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

	private static string Text(decimal value) => value.ToString(CultureInfo.InvariantCulture);

	private static string Hex(int bytes)
	{
		var text = new StringBuilder(bytes * 2);
		for (int i = 0; i < bytes; i++)
			text.Append(UnityEngine.Random.Range(0, 256).ToString("x2", CultureInfo.InvariantCulture));
		return text.ToString();
	}

	private static string Sha512(string value)
	{
		using var sha = SHA512.Create();
		var text = new StringBuilder(128);
		foreach (var part in sha.ComputeHash(Encoding.UTF8.GetBytes(value)))
			text.Append(part.ToString("x2", CultureInfo.InvariantCulture));
		return text.ToString();
	}
}
