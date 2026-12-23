# Working with the slot UI

This repository is the Unity package `com.biznetx.flappytemplate`. In a consuming game, read this file under `Packages/com.biznetx.flappytemplate/` in Unity, or resolve the package location from `Packages/packages-lock.json`. Check the installed `package.json` before using an API. The game modal methods and explicit round cost require 1.0.135 or later.

## Find the integration first

- Read [setup](README.md#getting-started), [Slot Layout](Runtime/_System/Ui/SlotLayout/README.md) and [the offline example](Runtime/_System/Ui/SlotLayout/UiSlotLayoutExample.cs). For package maintenance also read [CLAUDE.md](CLAUDE.md).
- In the game, find the active scene, its `UiSlotLayout` and the controller subscribed to `OnPlay`. Check prefab overrides for Skin, Follow State, Offer Free Spins and Allow Auto. Reuse the controller. A second listener that sends bets can charge twice.
- If starting fresh, use **GameObject → UI (Canvas) → FlappyBet → Slot Game** once. Leave Skin empty for Classic. Put game artwork in `Background`, gameplay in `Stage` and game dialogs above the full layout on a separate sibling layer with a raycast-blocking backdrop. Keep game code in the game repository. Changes to `Library/PackageCache` disappear on update.

## Data the bar needs

| Source | Responsibility |
| --- | --- |
| Hosted, Follow State enabled | The layout reads limits, levels and precision from `ON_SYSTEM`, funds and currency from `ON_BALANCE`, and listens for history and errors. The game handles its own round state and result. Use events and validate fields, since Unity can create empty DTOs. |
| Practice or manual state | Call `Bet.Configure(minimum, maximum, decimalPoints, steps)`, then `Bet.Set(value)` and `SetBalance(new BalanceDto { Balance = "100.00", Currency = "USD" })`. Refresh the balance with the settled amount. Use decimals in currency units and invariant strings without grouping. |
| Stake | `OnBetChanged` supplies one stake. `OnPlay(string amount)` supplies the total including `Bet.Count`. Use the supplied total exactly once. Read `Bet.Amount` or `Bet.Total` for numeric calculations. Display labels can be rounded, grouped or hidden. |
| Game | Set `Playable` from session readiness. Set `GameInstructions` for native rules. Hosted WebGL can use the configured rules viewer. Read `ShowGameHints` at startup and again on `OnGameHintsChanged`. Pair event subscriptions with removal on teardown. |

## Classic controls from 1.0.138

- Home uses the host’s `SystemDto.ReturnUrl` or the explicit `layout.Navbar.ReturnUrl` override. Leave both empty to hide it. The navbar handles navigation.
- Classic sends `SetSpinSpeed(int level)` to components on the layout GameObject at startup and on selection. A controller can also read `layout.SpinSpeed`. Levels 0, 1 and 2 mean Normal, Turbo and Super Turbo. The layout only stores and reports the selection. Each game defines the behaviour of its levels. Keep server timeouts, results, stake and round submission unchanged.
- From 1.0.139, `SpinSpeed` reports the effective level. A 0.5-second hold on Play or its Space shortcut temporarily selects Super Turbo. Release restores the saved preference. Handle both changes during a round and never submit through `SetSpinSpeed`. From 1.0.141 a continued hold repeats at the same stake after each `EndRound`. Use the existing `OnPlay` or `OnFreeSpin` listener once per round. Keep the round open through all features. A game must never add its own hold timer or resubmit on release. Call `CancelRound()` for a confirmed rejection.
- From 1.0.144, call `layout.SetPlayOnPointerDown(true)` to opt into immediate Classic Play and tap-to-skip for this layout. A fresh press on the busy triangle or Space sends `SkipSpin()` to the layout GameObject. Handle presentation only. Never queue a spin or send a bet from that callback. The first press plays once, the 0.5-second hold boosts speed, and repeats require settlement. Auto’s square only stops Auto. Call `SetPlayOnPointerDown(false)` on teardown if the layout stays alive.
- Classic’s Hotkeys dialog has a separate **Show hotkey markers** preference, off by default. Register game buttons through `layout.AddHotkey` or pair `layout.AddHotkeyMark` with an existing binding. These follow the same preference as the built-in controls.

## Native How to Play from 1.0.140

Read [the exact API and lifecycle](Runtime/_System/Ui/SlotLayout/README.md#native-how-to-play) and [the complete example](Samples~/Native%20How%20to%20Play/NativeHowToPlayExample.cs). Use the existing Classic layout and set `layout.HowToPlayContent` to a method accepting `SlotHowToPlayContext`. The menu prioritizes it in hosted WebGL and practice, including when the server has no slides. The static viewer is a separate HTML path. Leave the builder null to keep the existing fallback.

- Set `HowToPlayWidth`, `HowToPlayHeight` and `HowToPlayHeaderHeight` in page pixels. Defaults are 408, fit to content and zero. Use `page.AvailableWidth` and `page.AvailableHeight` for the measured viewport.
- Create game-owned UI below `page.Content` and optional tabs below `page.FixedHeader` once. In `LayoutChanged`, reflow the same objects and call `SetContentHeight` with the full scrolling height. Use `ScrollTo`, `OffsetOf` and `ScrollChanged` for navigation. Call `layout.RefreshHowToPlay()` after content or language changes.
- Pair `Opened` and `Closed` for playback. Release external subscriptions in `Disposed`. Clear the builder on teardown only if it is still yours. The layout handles input locking. No game modal reservation, second window, server slide request or extra bet listener is needed.
- Keep game rules, translations, payout calculations, prefabs, art and animation code in the game. Verify resizing, tab jumps, wheel, touch, Escape, repeated openings, late server events and teardown in a test session.

## One paid round

1. Validate readiness, stake, currency and the absence of an outstanding request. Both Play and Auto raise `OnPlay`. Use the game's actual bet ID, payload and server contract. The layout never sends the bet for you.
2. Call `BeginRound()` when submitting. Keep the round open through the full result, including cascades and any game-awarded features. Apply authoritative balance updates as they arrive. The bar defers their display.
3. Call `EndRound(totalReturn)` once after presentation. Pass the gross payout in currency units, including zero on a loss. For a confirmed rejection call `CancelRound()` if still pending. Follow State handles early server errors. Recover unknown outcomes from server state before retrying. On `OnRoundResumed` restore the board without resending the stake.

## Game-owned dialogs and Bonus Buy

The game owns its entry button, offer list, prices, confirmation, network request, rules, artwork and feature playback. There is no package shop to configure. Preserve a game's existing custom UI.

- Open only if `layout.TryBeginGameModal()` returns true. It blocks bar controls and layout shortcuts, sets `Asking` and stops Auto between rounds. It refuses overlapping dialogs, the open menu and active rounds. Draw the dialog in the game. Guard independent game shortcuts with `Asking` and `MenuOpen`.
- Pair every successful open with `EndGameModal()` on dismissal, including Escape, cancel and teardown. Only the owner releases the lock. Recheck the latest cost, base stake, currency, session and funds on confirmation. The server validates the purchase. Keep the game locked against duplicate submits.
- When submitting a distinct charge, call `BeginRound(cost)` with the full price in currency units and release the modal in the same action. For a 1.00 base bet and a 50.00 total price pass `50m`. The cost feeds the pending balance and Classic history. It leaves the base bet unchanged and sends no request. On cancellation before submission release only the modal.
- **Offer Free Spins** handles separate platform grants through `ON_FREESPIN` and `OnFreeSpin`. Turn it off in games without a grant handler. Never route purchases or game-awarded features through this API.

## Verify

Use practice data or a test session. Check desktop and portrait, changing digit counts, manual spin, Auto and stop. Check that Space, bet keys and clicks cannot pass through a game modal, dismissal restores controls, and a custom charge records one correct cost and return. After a package change wait for Unity to finish importing assets **and** reloading scripts before testing in Play Mode. Keep credentials, local paths and game assets out of the public package.

For Classic menu changes, test a WebGL player built from a saved scene with the inactive Navigation transform scaled to zero. Open the menu on desktop and in portrait. Check that the rows are visible, Settings opens by pointer or touch, and the menu reopens after dismissal. Checking only `MenuOpen` misses an invisible panel.
