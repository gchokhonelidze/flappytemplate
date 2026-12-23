# Slot Layout

[← All documentation](../../../../)

Classic is the default slot layout. Leave Skin empty to use it on the prefab or a layout created from code. Assigning a skin keeps the skinned layout and its outcomes strip.

```csharp
layout.OnPlay.AddListener(amount =>
{
    layout.BeginRound();
    Emitter.Inst.OnBet(new[] { new BetDto { Id = "default", Amount = amount } }, null);
});

// Optional, only for games that accept platform grants.
layout.OnFreeSpin.AddListener(() =>
{
    layout.BeginRound();
    Emitter.Inst.OnFreespin();
});

layout.EndRound(win);     // the reels have stopped
```

**GameObject → UI (Canvas) → FlappyBet → Slot Game** puts everything a slot game's scene needs in it, and nothing it
already has: `FlappyManager`, `FlappyCanvas`, `FlappySlot` — the canvas with this page on it — and an EventSystem.
**Slot Layout** beside it is the page alone, for a canvas of the game's own, and `UiSlotLayout.Create` is the same from
code. A working game to take apart is in the package's samples: **Package Manager → FlappyBet Template → Samples → Slot
Demo**. It plays with no token and no connection.

Put the game in `Stage` and the backdrop in `Background`.

*Describes package 1.0.144. Update this file with the code — and **README.html** beside it, which is the same content
laid out for a browser, with the arrangements drawn.*

## Native How to Play

From 1.0.140, a Classic slot can supply an illustrated guide inside the existing How to play dialog. The same code runs in the Editor and WebGL, with or without a host. The game owns the words, locale, artwork, interactive objects and any tabs. The package owns the window, title, close button, backdrop, clipping, scrolling, input and transitions.

**Install the working example** from Package Manager → FlappyBet Template → Samples → Native How to Play. Attach [NativeHowToPlayExample.cs](../../../../Samples~/Native%20How%20to%20Play/NativeHowToPlayExample.cs) to the existing Classic layout with Skin empty. Open Menu → How to play. The diagrams work without assets. Assign a sprite for your own symbols. Tap Details to change the document height and use the tabs to jump between diagrams.

### Public API

```csharp
// FlappyTemplate.UiSlotLayout
public Action<SlotHowToPlayContext> HowToPlayContent { get; set; }
public float HowToPlayWidth { get; set; }         // 408
public float HowToPlayHeight { get; set; }        // 0 fits the document
public float HowToPlayHeaderHeight { get; set; }  // 0 hides the row
public void RefreshHowToPlay()

// FlappyTemplate.SlotHowToPlayContext
public RectTransform Content { get; }
public RectTransform FixedHeader { get; }
public bool IsOpen { get; }
public float AvailableWidth { get; }
public float AvailableHeight { get; }
public float ScrollOffset { get; }
public float MaxScrollOffset { get; }
public void SetContentHeight(float value)
public float OffsetOf(RectTransform target)
public void ScrollTo(float offset, bool smooth = true)
public void ScrollTo(RectTransform target, bool smooth = true)
public event Action LayoutChanged
public event Action<float> ScrollChanged
public event Action Opened
public event Action Closed
public event Action Disposed
```

### Integration

Keep one registration on the existing layout. Register in the game controller’s OnEnable or after creating the layout. Set the size preferences before assigning the builder. This minimal component accepts an existing UI prefab designed with a vertical layout and a preferred height.

```csharp
using FlappyTemplate;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameGuide : MonoBehaviour
{
    [SerializeField] private UiSlotLayout layout;
    [SerializeField] private RectTransform guidePrefab;

    private void OnEnable()
    {
        layout.HowToPlayWidth = 780;
        layout.HowToPlayHeight = 600;
        layout.HowToPlayHeaderHeight = 0;
        layout.HowToPlayContent = Build;
    }

    private void Build(SlotHowToPlayContext page)
    {
        var view = Instantiate(guidePrefab, page.Content, false);
        view.anchorMin = view.anchorMax = view.pivot = new Vector2(0, 1);
        view.anchoredPosition = Vector2.zero;
        page.LayoutChanged += () =>
        {
            view.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, page.AvailableWidth);
            LayoutRebuilder.ForceRebuildLayoutImmediate(view);
            float height = LayoutUtility.GetPreferredHeight(view);
            view.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            page.SetContentHeight(height);
        };
    }

    private void OnDisable()
    {
        if (layout && layout.HowToPlayContent == Build)
            layout.HowToPlayContent = null;
    }
}
```

**Priority.** The registered builder wins over HTML and GameInstructions. Opening it sends no slide request. An empty list leaves the Classic entry available and subsequent slide updates leave the native guide alone. With the builder unset, the original WebGL HTML choice and native GameInstructions fallback apply. For the slot path use the menu or call `layout.Navbar.ShowHowToPlay()` after the first layout pass. The static `HowToPlay.Show()` is the standalone HTML viewer.

**Sizing.** Width and height are preferred outer dimensions in page pixels. The window fits the parent and intersects the screen safe area on screen-space canvases. A world-space canvas uses its layout rect. AvailableWidth and AvailableHeight describe the actual scroll clip in local UI units after caption, border, padding and optional header. Classic hides the scrollbar. The fixed row belongs under FixedHeader and uses its actual rect height, which can shrink on short screens. Leave the preference at zero for no row. The two supplied roots belong to the package. Parent your UI beneath them and lay it out from the top. Report the full scrolling height with SetContentHeight, excluding the header. Call it again after asynchronous or interactive size changes.

**Lifecycle.** Build creates elements once on first use. LayoutChanged runs after building, on reopening, on resize and on RefreshHowToPlay. Reposition existing elements there. Request a refresh after changing translations or data. A closed guide refreshes when next opened. ScrollChanged receives the offset after layout and while scrolling. Opened runs once per presentation after the initial layout. Start animations there and stop them on Closed. The package removes the scroll listener and parks the inactive roots between openings. Replacing or clearing the builder or disabling the layout releases those roots and invokes Disposed. Remove external subscriptions and release game-owned resources there. A disabled layout builds again on its next opening.

**Navigation.** Connect a tab with `tab.onClick.AddListener(() => page.ScrollTo(heading))`. Use `page.ScrollTo(0f, false)` for an instant jump. Offsets increase downward in local units from the content top. OffsetOf takes a descendant of Content. To mark the active section, compare its heading offset with ScrollOffset and handle the last section at MaxScrollOffset. All destinations clamp to the document. The native ScrollRect handles wheel and touch inertia. Manual scrolling interrupts smooth navigation. Resizing keeps the old offset as far as the new document permits.

**Input.** The existing window owns focus, Escape and backdrop dismissal. While open, Asking is true, the package suppresses gameplay shortcuts, and TryBeginGameModal refuses another dialog. Keep independent game input behind Asking and MenuOpen. Leave EndGameModal to the owner of a successful TryBeginGameModal call.

## The arrangements

Classic opens Settings, Statistics, Game history, Fairness, Hotkeys, Sound and How to play. Home appears last when Navbar.CanReturn accepts the host return URL or the game’s Navbar.ReturnUrl override. Settings shows Spin speed first and outlines the selected mode in the current accent. Below Enable hotkeys, press the color circle to open the palette. Choose a swatch to apply it or press Escape to dismiss the palette. Settings remembers the accent, spin speed, balance visibility and hint preference locally. The Play rim and Auto arrows stay white. The inner Play symbol and the countdown pill use the accent. Use HowToPlayContent for illustrated rules or GameInstructions for the text fallback and refresh game hints from ShowGameHints when OnGameHintsChanged fires. SlotClassicMenu.cs records completed paid spins for this layout and shows the latest 50 in history. Server fairness tools remain accessible from Fairness.

SpinSpeed is 0 for Normal, 1 for Turbo and 2 for Super Turbo. Classic calls SetSpinSpeed(int level) on components on the same GameObject at startup and when the selection changes. A controller added later can read layout.SpinSpeed. Each game decides what the levels mean. The controls leave animation timing and AutoOptions.Delay unchanged. The speed callback must never place a bet or restart a round.

By default, a quick mouse or touch tap plays on release. Holding Play for 0.5 seconds starts the first spin in temporary Super Turbo. Space starts on key-down when hotkeys are enabled.

For immediate Classic Play, call layout.SetPlayOnPointerDown(true) once when attaching the game controller. The option defaults to false on each layout. A primary press now starts one spin immediately. A fresh press on the triangle or a fresh Space key-down during a manual spin sends SkipSpin() to components on the layout GameObject. The game may accelerate the current animation. The handler must never place a bet or queue another round. Releasing either press cannot play again, even after settlement. Call layout.SetPlayOnPointerDown(false) to restore the default. Changing the option cancels any hold.

For immediate Play and Space, holding for 0.5 seconds activates temporary Super Turbo without resubmitting the first spin. A continued hold repeats at the same stake only after settlement. Release or drag off Play to stop repetition and restore the saved speed. The current round finishes normally. The Auto square only stops Auto.

The game handles one OnPlay or OnFreeSpin per round. The layout waits for BeginRound and EndRound before repeating. Call EndRound only after all cascades and features finish. A rejected request must call CancelRound. Missing acknowledgement never triggers a retry. Losing focus, opening a dialog, changing stake or currency, insufficient known funds, and errors stop repetition. A free-spin hold cannot start paid play.

Classic starts with round keys and a Silver accent (#E1E4EB) over a transparent black fade. The fade starts fully transparent and matches the preview’s 64.4% opacity at the bottom. In Linear projects the alpha values account for linear blending. Classic hides the top strip and any old divider saved with the scene. Play shows thin circular arrows at rest. A separate atlas holds menu icons. Amounts and captions use DM Sans ExtraBold with a black outline. Classic buttons scale to 94% in 120 ms while pressed and brighten by 20% on hover over 160 ms. There is no ripple. During a manual round Play shows a stationary outlined triangle. During autoplay it shows a centered outlined square. For a finite run, a pill under the Auto arrows replaces the Auto label and shows the spins still queued, excluding the current spin. The pill uses the Play fill and the selected accent for its border and digits. Unlimited runs keep the Auto label. The win display counts up over 420 ms. Menu and popovers rise 12 page pixels and fade in over 130 ms. Centered dialogs take 180 ms. Selection and keyboard focus stay visible. Hotkeys can display small key markers on bound controls. Markers start hidden. The menu and popovers use DM Sans SemiBold. Both fonts ship in the package under the SIL Open Font License. The stage fills the space above the controls. Balance, Win and Bet have reserved columns sized to the viewport. On an upright phone Bet takes what it needs in the middle and the other two share the rest. On a wide screen the bar is 686 units long, about 770 page pixels at its largest, and stands in the middle of the page. Each column holds an amount with eight decimals and little more. An upright phone keeps about 20 page pixels clear at either side and about 12 under Play. On upright phones and narrow, nearly square screens they share a row above the controls. Classic also uses Stack below 520 page pixels wide when the width is less than 1.4 times the height. The three amounts share one size, up to 17 units on an upright phone and 19 on a wide screen. When there are too many digits for the room, all three get smaller together. Digits are never condensed, and a changing digit count never moves the buttons or popover anchors.

```
Wide or landscape
Menu    Balance    Win    (−) Bet (+)    Auto    (Play)

Upright phone
Balance          Bet             Win
Menu      (−)   (Play)    (+)   Auto
```

Menu, Bet and Auto open above the controls. Classic restores the Navigation container to unit scale at runtime, even in scenes saved with a zero-scale override. No prefab edits are required. The menu icon accepts taps across the full button area even during the press effect. Pick a level to set the stake and close the popover. Games without levels or with custom steppers keep the full bet editor. Auto retains its simple and advanced modes. The menu opens centered dialogs. Tall panels scroll without a visible scrollbar.

### Assigned skins

Picked from the screen in page pixels, so the same screen is arranged the same way in every game.

```
Row — a desktop, a tablet, a phone on its side          Stack — a phone upright

outcomes                                                outcomes
                     stage                                        stage
                                                                   win
                                                        =       ( PLAY )      auto
   = | balance    win    [ bet ^v ( PLAY ) auto ]       balance            [ bet ^v ]
```

| Shape | When |
| --- | --- |
| **Stack** | Taller than wide, and under 760 page pixels of width. |
| **Side** | Wider than tall, and under 480 page pixels of height: a phone on its side. Arranged as Row is. |
| **Row** | Everything else. A tablet held upright is wide enough for it. |

**The bar is in the middle of the page**, not across it: the same width on every wide screen, with the backdrop either side.
On an upright phone it is the whole width. Play is taller than the bar and stands out over its top.

A unit is a page pixel on a phone and grows on a page bigger than 800 × 600. That is worked out from the page and not from
the canvas, so a game with another **Canvas Scaler** comes out the same size. The bar never takes more than a fifth of a
wide screen's height, or a third of an upright phone's: past that everything in it is drawn down together.

**The menu** is the [navbar](../Navbar/), folded into the button at the start of the bar. It opens up from the bar, a picture
and a word to a row; a press on a row, anywhere else, its button again, or Escape closes it, and so does a window. `MenuOpen`
is the same from code. A button of the game's own in the navbar is a row like the rest.

Classic keeps the shortcut list available on touch screens. The standard [navbar](../Navbar/) hides its hotkeys row on touch screens.

## Skins

**Create → FlappyBet → Slot Skin**, then drop it on the layout. Editing a skin repaints every layout wearing it as you
type; `layout.Skin = other` changes the whole page at once.

Each part has a **face**:

| Field | What it does |
| --- | --- |
| Sprite | The game's own art: wood, stone, metal. Needs **9-slice borders**, since a part is a different size on every screen. Empty draws the part from the colours. |
| Sprite Tint | Over the sprite. White leaves it as painted. |
| Sprite Scale | How thick the 9-slice borders are drawn. More is thinner. |
| Fill, Border, Border Size, Radius | The drawn part, when there is no sprite. |
| Ink | The lettering and the drawn glyphs on it. |

| Face | Dresses |
| --- | --- |
| Top Bar, Bottom Bar | Behind the outcomes, and the bar. |
| Chip, Chip Win | The outcomes, and one that paid its stake back or more. |
| Panel | What the bet, Play and Auto are in. The arrows and Auto are lettering on it, in its ink. |
| Play | Play. Round where it is drawn; a sprite keeps its own shape. |
| Free Spin | The free spins' badge, and Play while they are being played. |
| Auto On | Auto while it is running. |
| Stop | Play while auto is running. |
| Hotkey Mark, Hotkey Hit | The key caps on the buttons, and one whose key is being hit. By colours only. |
| Nav Bar | The menu, by colours only. **Nav Icons** are pictures in place of its glyphs. |

Lower, Raise, Play Icon, Stop Icon, Menu, Close and Coin are sprites of the game's own; each is drawn when left empty.
Sprites may be given a transparent margin, but the press area is the whole part.

**The page's windows are not skinned**: the bet, auto, All in? and the free spins' two are the same [`UiWindow`](../Window/) that the
sound, fairness and statistics windows are, at those windows' widths, in their text sizes and colours, and read from their
styles. Whichever window a player opens looks like the last, in every game. They keep to the screen the way those do:
drawn smaller where it is too narrow for them, scrolling where it is too short.

## The bet

`layout.Bet` is a `SlotBet`. It fills itself in from `ON_SYSTEM` — `MinBet`, `MaxBet`, `BetLevels`, `DecimalPoints` — and from
the currency in `ON_BALANCE`.

**It starts at the first bet level**, the first one that may be bet: those under the minimum are passed over. `DefaultBet` is
not used. It starts again there when the coin changes, and when the minimum is raised over it.

| On the bar | What it does |
| --- | --- |
| Minus and plus, or arrows | Step to the next level in that direction. |
| The amount | Opens the bet window. |

| In the full bet editor | What it does |
| --- | --- |
| The amount | Can be typed. A comma is read as a point, and it is kept inside the limits. |
| ½ and ×2 | Half and double, kept inside the limits. |
| Min | The minimum, rounded **up** onto the coin's steps: never a stake of nothing. |
| Max | Asks **All in?** first. |
| Bet levels | The server's `BetLevels`, all of them. Levels that may not be bet are left out. With none from the server: ten, a hundred, a thousand and ten thousand times the minimum. |
| The game's own settings | See [Settings](#settings). |

Whatever is pressed is the stake at once; **OK**, Escape, the × or a press outside only close it.

Set `Bet.Count` in a game whose bet is several stakes — balls, lines. The server's maximum is for the whole bet, so it
is shared between them, and Play says `10 × 0.5`.

### All in?

Max asks before it sets the stake to the maximum, or to as much of it as the balance covers. **Yes sets the stake and
bets nothing** — Play is still to be pressed.

One button has a ring round it, Yes to begin with, in this and every dialog of the page. The **arrows** and **Tab** move the ring, as the mouse does,
**Enter** presses the button it is on, and **Escape**, the window's × or a press outside is No. The page's own keys wait meanwhile;
`layout.Asking` is there for a game with keys of its own. These work whether or not the player has hotkeys switched on.

**The menu, the bet window and the auto window are gone through with Tab** — for a player who has hotkeys switched on.
Tab puts a ring round the first button or box, and moves it on; Shift+Tab moves it back. **Enter presses the button it is
round.** A box it comes to is ready to be typed in, its number selected, and Tab leaves it for the next, keeping what was
typed. A press of the mouse puts the ring away. With no ring, Enter is Start in the auto window and closes the bet window;
Escape closes either, and the menu, whether hotkeys are on or not.

## Game-owned dialogs

Each game owns its Bonus Buy button, shop, prices, confirmation and feature playback. The package supplies no purchase UI. The separate Offer Free Spins setting handles casino grants. Turn it off unless the game implements OnFreeSpin.

Put a custom dialog and its input-blocking backdrop on a sibling layer above the layout. Show it only when `layout.TryBeginGameModal()` succeeds. This requires an active layout between rounds with the menu and dialogs closed. It stops Auto, blocks layout shortcuts and bar buttons, and sets `layout.Asking`. The game still handles its own shortcuts and focus.

Call `layout.EndGameModal()` on every dismissal, including cancellation and teardown. It preserves Playable and leaves Auto stopped. On confirmation, validate the latest offer and submit through the game’s own server contract. Call `layout.BeginRound(cost)` at submission and dismiss the modal in the same action. Pass the full price as a decimal in currency units. A price of 50.00 uses `50m`, even when the base stake is 1.00.

The cost changes the pending balance and the stake recorded by Classic. It leaves the selected bet unchanged. Neither overload sends a request. Apply the server balance and call `EndRound(totalReturn)` once after all feature spins finish. A rejected request uses `CancelRound()`. Cancelling before submission only closes the dialog.

## The round

A server answers a bet with the outcome, the win and the balance with the win in it, all at once and long before a reel
has stopped. So:

| Call | What it does |
| --- | --- |
| `BeginRound(cost)` | Uses an explicit total cost for the pending balance and Classic statistics. |
| `BeginRound()` | Nothing can be pressed, the stake comes off the balance, and what the server sends waits. |
| `EndRound(win)` | The outcomes, the balance and the win are shown, and Play is back. |
| `CancelRound()` | Everything goes back to what the server last said. |

An error that comes before the server has taken the bet is the bet being refused, and cancels the round by itself. An
error after that is about something else, and the round goes on.

### Games with actions of their own

In some games the bet is only the start: the player opens boxes, takes cards or cashes out before there is a win. The
page knows nothing of that and needs nothing for it. `BeginRound` when the bet goes out, `EndRound` when the win is in,
however long and however many messages there are between them; the bet, the settings and Play wait meanwhile, and the
game's own controls go in the `Stage`.

Two things are the page's, from the server's `Running` — which a single game has from the bet to the win:

- **An error in the middle** — a box that may not be opened — leaves the round going.
- **A page opened in the middle** of one, by a reload, is in a round from the start: `OnRoundResumed` is raised, and
  nothing can be bet and no free spins are offered until it is over. The game puts its board back from the state. When
  the server says it is no longer running the page comes out of it by itself; `EndRound` gives it the win to show.

**Auto only places bets.** It cannot do what comes between a bet and its win: only the game knows what that is. A game
like this either looks at `layout.Auto.Running` and does it for the player, or turns **Allow Auto** off.

## Outcomes

The newest is at the left: it slides in from there, the rest move along to let it, and the last one fades off the end. Any
that come while it is sliding join in. A press on one opens the bet, in whatever `History.BetInfoSheet` is.

**What the chip says is what the sheet says.** The pill at the top of the sheet is the chip that was pressed, drawn bigger:
the same words, in the same face of the skin. What a bet paid, as a multiple of its stake, unless the game says how its
outcomes are written — once, for both:

```csharp
layout.OutcomeText = bet => UiHistory.Read(bet, "roll");
```

A chip or a window of the game's own asks `layout.OutcomeOf(bet)`, of a `HistoryDto` or of a `TransactionPublic`, so that it
says it too. **Write Result** off leaves the pill to the game.

## Free spins

The casino gives a player free spins, and the server says so with `ON_FREESPIN`: when they open the game, when they are
given more, and after every bet. **Holding some does not make anything play them.** A `BET` is an ordinary bet however
many there are, and only `FREESPIN` spends one. So playing them is a mode of the page's, and skipping is only its being
off.

| When | What the player sees |
| --- | --- |
| Some are given | A dialog: how many, at what stake, until when — **Play** or **Skip**. Never in the middle of a round: it waits for the reels. Asked once a grant, so a reconnect does not ask again. |
| Skipped | A small badge on the edge of Play with how many there are, for as long as there are any. A press on it asks again — play, or skip. Not during a round. |
| Being played | Play in the **Free Spin** face, the badge counting down, and the spin's own stake in the place of the bet, which cannot be changed. Nothing comes off the balance. |
| More are given meanwhile | A toast. They are simply added. |
| A battle's are given | A toast, and they are played without asking, as the web front does. |
| The last one ends | A dialog with the total won. Until it is answered nothing can be played: Play bets the balance from there, and a player still pressing it would be betting without having meant to. |
| They are taken back, or run out | A toast, and the page is back to betting. |

A game does one thing for it, the `OnFreeSpin` above: begin a round as for a bet, and send `FREESPIN`, which carries
nothing. The server chooses the bet place and the settings, so a game with settings of its own draws what comes back in
the outcome rather than what the player had chosen. A game that has no free spins turns **Offer Free Spins** off.

The stake is shown in the currency it came with. One given during the session is told of in dollars, and in the player's
own coin from the next message on.

## Auto

**Auto**, beside Play, opens a window with two modes. **Simple** is how many rounds, and nothing else. **Advanced** is what to
do after a loss and after a win, and when to stop. **Start auto** raises `OnPlay` once a round, the way a press on Play does,
and the next time when the game has called `EndRound`. A game does nothing for it. While it runs the bet waits, Play is
**Stop**, and Space presses that. Stopping lets the round in progress end.

```
             Auto            x                      Auto               x
[  Simple  |   Advanced  ]        [   Simple    |     Advanced    ]
Number of rounds                  Loss                  Stop (o  )
[ 10 ] [ 25 ] [ 50 ] [ 75 ]       [ Reset | +% | −% ]      [  4 % ]
[ 100 ] [ 500 ] [ 1000 ]          [ Every | Streak  ]      [  3   ]
[       Start auto        ]       Win                   Stop (o  )
                                  ...
                                  Stop if                    (  o)
                                  Balance under       Balance over
                                  Bet over          Number of bets
                                  [           Start auto          ]
```

Each mode keeps its own choices, and only the one that is open when it is started counts.

| Option | What it does |
| --- | --- |
| Loss, Win | A round that paid its stake or more is a win, and any other is a loss. Read from the server's own history where it has come, so a game that gives `EndRound` no win is still told apart. |
| Stop | Stops after one. |
| Reset | The stake auto was started with. |
| +%, −% | The stake, raised or lowered by that much. **Never over the maximum nor under the minimum.** A percentage smaller than the coin's steps adds up: 4% of 0.10 is 0.11 the third time. |
| Every, Streak | How many of them it takes: every third loss, or three in a row. |
| Balance under, over | Stops when the balance has gone past it. |
| Bet over | Stops rather than place a bet over it. The whole bet's, where it is several stakes. |
| Number of bets | Stops after so many. |

Empty, or 0, is no limit; what an empty one means is written in it faintly until it is typed in. The switch over the limits turns all of them off and keeps the numbers. What the player chose is
kept for as long as the page is open.

It also stops, with a toast saying why, **when the balance does not cover the next bet**, and with none on any error from
the server, on a cancelled round, and when the coin changes. When it has stopped the stake is back at what the player had
set.

**Free spins are skipped.** Auto bets the balance: starting it turns them off, and some given meanwhile are told of in a
toast instead of asked about. The badge on Play is there to play them when it has stopped. A battle's are skipped the
same way.

### What a game shows of it

| Field | |
| --- | --- |
| Allow Auto | Whether there is an Auto at all. Off, the bar closes up round Play. `AllowAuto` is the same from code; turned off while auto is running it stops it. |
| Auto Options | A tick for each mode and each option above, the numbers the simple one offers, and **Delay**, the seconds between a round and the next bet. |

What is not ticked is not in the window, which is only as big as what is, and does nothing. With one mode there are no tabs
for two. With nothing ticked at all
Auto starts as it is pressed and goes on until it is stopped. `AutoOptions` is the same from code.

```csharp
layout.AutoOptions.Advanced = false;     // rounds, and nothing else
layout.AutoOptions.Rounds = new[] { 5, 10, 25, 50 };
layout.AutoOptions.OnLoss = false;       // only wins, and the limits
layout.AutoOptions.BetOver = false;
layout.AllowAuto = false;                // none at all
```

## Settings

```csharp
layout.AddStepper(new SlotStepper
{
    Label = "Lines",
    Value = () => lines.ToString(),
    Less = () => lines--,
    More = () => lines++,
    CanLess = () => lines > 1,
    CanMore = () => lines < 20,
});
```

They are in the bet window, under the levels. `Value` is asked for, so nothing has to be told when it changes. `Label` goes
through the translator.

## Keys

The same in every game, under the player's own `keyboard` setting — see [Hotkeys](../Hotkeys/). Off with **Bind
Hotkeys**.

| Key | |
| --- | --- |
| Space | Play, and Stop while auto is running |
| ↑ ↓ | The bet level up, down |
| B | The bet window |
| W | Auto. Not bound with **Allow Auto** off |
| M | The menu |
| F | Asks about the free spins. Not bound with **Offer Free Spins** off |

Classic remembers the Show hotkey markers preference in Menu → Hotkeys. It starts off. Enabling markers leaves keyboard input unchanged. The caps appear when hotkeys are enabled on a non-touch device. They follow the current bindings on the bar, available free spins, game buttons and custom bet steppers. A cap lights when the shortcut fires. Assigned skins use the layout’s Show Hotkey Marks setting.

### Keys of the game's own

```csharp
layout.AddHotkey(KeyCode.B, "Cash out", cashoutButton);   // the key, its row in the hotkeys window, and a mark

layout.AddStepper(new SlotStepper
{
    Label = "Lines",
    LessKey = KeyCode.Z,                                   // a setting's less and more, also with the window shut
    MoreKey = KeyCode.X,
    ...
});

Hotkeys.Bind(KeyCode.T, "Turbo", ToggleTurbo);             // a key with an action rather than a button,
layout.AddHotkeyMark(turboPanel, KeyCode.T);               // and a mark for it
```

They wait with the page's own while the player is being asked something, and come and go with the page. A key of the
page's own given to `AddHotkey` is the game's until `RemoveHotkey` gives it back, and the mark moves with it. In a game
without this page it is [`UiHotkeyMark.On`](../Hotkeys/) that does the same.

## From code

| | |
| --- | --- |
| `Create(parent, name, skin)` | Builds the page under a parent and fills it. |
| `Skin` | What it looks like. |
| `Shape`, `OnShapeChanged` | The arrangement, and when it changes: where a game refits its board. |
| `Background` | The whole page, behind everything: the backdrop goes in here. |
| `Stage` | The rect between the outcomes and the bar, which only the top of Play reaches into. The game goes in here, or a camera is fitted to it. |
| `Bet` | The stake and its limits. |
| `History` | The outcomes, drawn with a `UiSlotChip`. Set `ElementPrefab` for a chip of the game's own; one taller than the bar is drawn down into it. |
| `OutcomeText`, `OutcomeOf(bet)` | How outcomes are written, on the chips and in the bet's sheet. |
| `Navbar` | The navbar. Add a button of the game's own to its list and call its `Rebuild`. |
| `MenuOpen` | Whether the menu is open. |
| `OnPlay` | Play was pressed. Carries the **whole** stake, as a BET sends it. |
| `OnBetChanged` | The stake changed. Carries **one** stake. |
| `SetBalance(dto)` | For a game with **Follow State** off. The limits go to `Bet`, the outcomes to `History`. |
| `BeginRound`, `EndRound`, `CancelRound`, `InRound` | The round. |
| `TryBeginGameModal()`, `EndGameModal()` | Reserve and release input for a game dialog. |
| `OnRoundResumed` | The page was opened in the middle of a round. |
| `ShowWin(win)` | The last win, between the balance and the bet, without ending a round. |
| `Playable` | Off while the game has a reason of its own to wait. |
| `OnFreeSpin` | Play was pressed and a free spin is to be spent. |
| `FreeSpins` | How many are left, at what stake, until when, and what they have won. |
| `PlayFreeSpins` | Whether Play spends them. |
| `PlayCaption` | The line under the triangle. Null leaves it to the layout. Classic hides the caption during manual rounds and autoplay. |
| `AllowAuto`, `AutoOptions` | Whether there is an Auto, and what its window shows. |
| `Auto` | What the player has chosen; `Running`, `Made` and `Left`. |
| `StartAuto()`, `StopAuto()` | The same as the window's Start and the page's Stop. |
| `OnAutoChanged` | It started, or stopped. |
| `Asking` | One of the page's windows is up. |
| `AddStepper`, `ClearSteppers` | The settings. |
| `AddHotkey`, `RemoveHotkey`, `AddHotkeyMark` | Keys of the game's own, and marks for them. |
| `ShowHotkeyMarks` | Whether the buttons say which keys press them. |

## Worth knowing

- **The rects are driven.** The inspector greys them out and says by what. Moving one by hand is undone at the next
  layout, on purpose.
- **A part the page has twice is removed** as the page wakes: one made in a scene that was open while the package was
  updated, and the prefab's own.
- **The menu takes no room**: it is over the game, and only while it is open.
- **The layout feeds the outcomes strip**, with its own *Follow State* off, so that an outcome can wait for the reels.
- **There is no turbo control yet.**
- **The free spins of a game's own** — three scatters — are the game's business, not this: they are part of a bet.
- **A skin's sprite without borders is stretched whole.** Set them in the Sprite Editor.
- On assigned skins the wave of a button's [ripple](../Ripple/) is drawn just outside it; *Waves* on the skin takes it off.

## Files

| File | |
| --- | --- |
| `UiSlotLayout.cs` | The component: the positions, the round, the server. |
| `ESlotShape.cs` | The shapes of screen. |
| `UiSlotSkin.cs` | The skin asset, and the face each part wears. |
| `SlotBet.cs` | The stake and its rules. Draws nothing. |
| `SlotBlocks.cs` | The balance, the win, the bet, Play, Auto and the free spins' badge. |
| `SlotClassic.cs` | Classic colours, amounts, fade and centered dialogs. |
| `SlotClassicShadow.cs` | Soft shadow and edge around Classic menus and windows. |
| `SlotClassicIcon.cs` | Classic key artwork and static play states. SlotClassicButton.cs handles pointer feedback. |
| `SlotPopover.cs` | Bet and Auto placement, scaling and scrolling. |
| `SlotBetWindow.cs` | The bet window. |
| `SlotKeyRing.cs` | Tab and Enter in the menu and the windows. |
| `SlotStepper.cs` | One of a game's own settings. |
| `SlotDialog.cs` | The dialog: All in?, and the free spins' two. |
| `SlotFreeSpins.cs` | The player's free spins, and whether they are being played. Draws nothing. |
| `SlotAuto.cs` | Auto's options, its rules and what the player has chosen. Draws nothing. |
| `SlotAutoWindow.cs` | The window they are chosen in. |
| `SlotWindowLook.cs` | What the page's windows are made of, from the other windows' styles. |
| `SlotCoin.cs` | The coin beside an amount. |
| `UiSlotChip.cs` | The outcome chip it comes with. |
| `UiSlotParts.cs` | What the blocks are made of. |
| `UiSlotLayoutExample.cs` | The least a game does with it, with no server. |
| `Editor/SlotLayout/UiSlotLayoutMenu.cs` | The two menu entries. |
| `Runtime/Prefabs/FlappySlot.prefab` | The page on a canvas. |
| `Samples~/Slot Demo/` | The sample: a game, three skins and a fake server. |
