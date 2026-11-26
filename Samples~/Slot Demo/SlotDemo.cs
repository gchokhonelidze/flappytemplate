using System;
using System.Collections;
using System.Collections.Generic;
using FlappyTemplate;
using TMPro;
using UnityEngine;

// A slot game wearing the template's page: five reels in the stage, and everything round them the layout's. The server is
// DemoServer, so it plays offline. The reels are for show - the server says what was won, and they are stopped to match.
//
// The whole of what a game does with the page is in Start and Spin: hear Play, begin the round, end it when the reels stop.
public class SlotDemo : MonoBehaviour
{
	private const int Reels = 5;
	private const int Rows = 3;

	private static readonly string[] Symbols = { "A", "K", "Q", "J", "10", "9" };
	private static readonly Color[] Inks =
	{
		new Color(1f, 0.42f, 0.38f),
		new Color(1f, 0.78f, 0.30f),
		new Color(0.48f, 0.86f, 0.50f),
		new Color(0.42f, 0.74f, 1f),
		new Color(0.78f, 0.58f, 1f),
		new Color(0.82f, 0.84f, 0.88f),
	};

	[SerializeField]
	private DemoServer server;

	[SerializeField]
	private UiSlotLayout layout;

	[Tooltip("The navbar's heart puts the next of these on the page. Nothing moves.")]
	[SerializeField]
	private List<UiSlotSkin> skins = new List<UiSlotSkin>();

	[Tooltip("Two settings of the game's own, in the bet window.")]
	[SerializeField]
	private bool showSettings;

	[Tooltip("Given two seconds in, so the dialog can be seen. G gives five more and C takes them back.")]
	[SerializeField]
	private int freeSpins = 3;

	private readonly RoundedBox[,] cells = new RoundedBox[Reels, Rows];
	private readonly TextMeshProUGUI[,] faces = new TextMeshProUGUI[Reels, Rows];

	private RectTransform board;
	private Vector2 fitted;
	private decimal won;
	private int skin;
	private int lines = 10;
	private bool turbo;

	void Start()
	{
		BuildBoard();

		layout.OnPlay.AddListener(Play);
		layout.OnFreeSpin.AddListener(PlayFreeSpin);
		StateManager.Inst.Events.OnHistory.AddListener(Result);
		StateManager.Inst.Events.OnError.AddListener(Refused);

		var canvas = layout.GetComponentInParent<Canvas>().rootCanvas.transform;
		var sheet = BetInfoSheetWindow.Create(canvas);
		layout.History.BetInfoSheet = sheet;
		layout.History.OnPicked.AddListener(bet => server.AskBet(bet.Id));

		layout.Navbar.Statistics.OnResetRequested.AddListener(server.ResetStatistics);
		layout.Navbar.Fairness.OnRandomizeRequested.AddListener(server.Randomize);
		layout.Navbar.Fairness.OnClientSeedRequested.AddListener(server.ChangeClientSeed);

		if (showSettings)
			AddSettings();

		// What the casino does, on a key: gives free spins, and takes them back.
		Hotkeys.Bind(KeyCode.G, "Give free spins", () => server.GrantFreeSpins(5));
		Hotkeys.Bind(KeyCode.C, "Cancel free spins", server.CancelFreeSpins);
		if (freeSpins > 0)
			StartCoroutine(GiveFreeSpins());
	}

	private IEnumerator GiveFreeSpins()
	{
		yield return new WaitForSecondsRealtime(2f);
		server.GrantFreeSpins(freeSpins);
	}

	void OnDestroy()
	{
		Hotkeys.Unbind(KeyCode.G);
		Hotkeys.Unbind(KeyCode.C);

		var manager = StateManager.Inst;
		if (manager == null)
			return;

		manager.Events.OnHistory.RemoveListener(Result);
		manager.Events.OnError.RemoveListener(Refused);
	}

	private void AddSettings()
	{
		layout.AddStepper(new SlotStepper
		{
			Label = "Lines",
			Value = () => lines.ToString(),
			Less = () => lines--,
			More = () => lines++,
			CanLess = () => lines > 1,
			CanMore = () => lines < 20,
			LessKey = KeyCode.Z,
			MoreKey = KeyCode.X,
		});
		layout.AddStepper(new SlotStepper
		{
			Label = "Turbo",
			Value = () => turbo ? "On" : "Off",
			Less = () => turbo = false,
			More = () => turbo = true,
			CanLess = () => turbo,
			CanMore = () => !turbo,
		});
	}

	/// <summary>The navbar's own button.</summary>
	public void NextSkin()
	{
		if (skins.Count == 0)
			return;

		skin = (skin + 1) % skins.Count;
		layout.Skin = skins[skin];
	}

	private void Play(string amount)
	{
		won = 0m;
		layout.BeginRound();
		server.Roll(SlotBet.Parse(amount), null);

		// Refused: the layout has already put the page back.
		if (layout.InRound)
			StartCoroutine(Spin());
	}

	// The same round, asked for another way. A real game sends Emitter.Inst.OnFreespin() here.
	private void PlayFreeSpin()
	{
		won = 0m;
		layout.BeginRound();
		server.FreeSpin();

		if (layout.InRound)
			StartCoroutine(Spin());
	}

	private void Result(HistoryDto bet)
	{
		if (layout.InRound)
			won = SlotBet.Parse(bet.WinAmount);
	}

	private void Refused(ErrorDto error)
	{
		// The layout says this one itself, in the player's language.
		if (error.Message == "freespins_expired")
			return;

		UiManager.Inst.OnShowToast.Invoke(new ToastOptions
		{
			Message = error.Message,
			Type = EToastType.Warning,
			HideAfter = TimeSpan.FromSeconds(3),
		});
	}

	private IEnumerator Spin()
	{
		Highlight(-1);

		float step = turbo ? 0.08f : 0.25f;
		float stop = Time.time + step * 2f;
		int stopped = 0;

		while (stopped < Reels)
		{
			for (int reel = stopped; reel < Reels; reel++)
			{
				for (int row = 0; row < Rows; row++)
					Face(reel, row, UnityEngine.Random.Range(0, Symbols.Length));
			}

			if (Time.time >= stop)
			{
				stopped++;
				stop = Time.time + step;
			}

			yield return new WaitForSeconds(0.05f);
		}

		Settle();
		layout.EndRound(won);
	}

	// A win is three of a kind along the middle row; a loss is a middle row with no such three.
	private void Settle()
	{
		int symbol = UnityEngine.Random.Range(0, Symbols.Length);
		for (int reel = 0; reel < Reels; reel++)
		{
			bool same = won > 0m && reel < 3;
			Face(reel, 1, same ? symbol : (symbol + 1 + reel) % Symbols.Length);
		}

		if (won > 0m)
			Highlight(1);
	}

	private void Highlight(int row)
	{
		for (int reel = 0; reel < Reels; reel++)
		{
			for (int at = 0; at < Rows; at++)
			{
				bool lit = at == row && reel < 3;
				cells[reel, at].SetBorderSize(lit ? 4f : 1f);
				cells[reel, at].SetBorderColor(lit ? Inks[1] : new Color(1f, 1f, 1f, 0.05f));
			}
		}
	}

	private void Face(int reel, int row, int symbol)
	{
		faces[reel, row].text = Symbols[symbol];
		faces[reel, row].color = Inks[symbol];
	}

	private void BuildBoard()
	{
		var backdrop = RoundedBoxBuilder.Create(layout.Background, "Backdrop").Fill(new Color(0.075f, 0.09f, 0.16f)).Raycast(false).Done();
		Stretch(backdrop.rectTransform);

		board = RoundedBoxBuilder.Create(layout.Stage, "Board").Fill(new Color(0.035f, 0.045f, 0.085f)).Corners(14f).Raycast(false).Done().rectTransform;
		board.anchorMin = board.anchorMax = board.pivot = new Vector2(0.5f, 0.5f);

		for (int reel = 0; reel < Reels; reel++)
		{
			for (int row = 0; row < Rows; row++)
			{
				var cell = RoundedBoxBuilder.Create(board, "Cell " + reel + " " + row).Fill(new Color(0.11f, 0.13f, 0.22f)).Corners(10f).Raycast(false).Done();
				cells[reel, row] = cell;

				var label = new GameObject("Face", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
				label.transform.SetParent(cell.transform, false);
				label.alignment = TextAlignmentOptions.Center;
				label.fontStyle = FontStyles.Bold;
				label.raycastTarget = false;
				Stretch(label.rectTransform);
				faces[reel, row] = label;
				Face(reel, row, (reel * 2 + row) % Symbols.Length);
			}
		}

		Highlight(-1);
	}

	// The board is as big as the stage has room for, on whatever screen it is.
	void LateUpdate()
	{
		if (board == null)
			return;

		var size = layout.Stage.rect.size;
		if (size == fitted)
			return;

		fitted = size;
		float cell = Mathf.Max(1f, Mathf.Min((size.x - 32f) / Reels, (size.y - 32f) / Rows));
		board.sizeDelta = new Vector2(cell * Reels + 12f, cell * Rows + 12f);

		for (int reel = 0; reel < Reels; reel++)
		{
			for (int row = 0; row < Rows; row++)
			{
				var rect = cells[reel, row].rectTransform;
				rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
				rect.sizeDelta = new Vector2(cell - 6f, cell - 6f);
				rect.anchoredPosition = new Vector2((reel - (Reels - 1) * 0.5f) * cell, ((Rows - 1) * 0.5f - row) * cell);
				faces[reel, row].fontSize = cell * 0.45f;
			}
		}
	}

	private static void Stretch(RectTransform rect)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
	}
}
