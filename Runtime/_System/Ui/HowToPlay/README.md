# How to play

[← All documentation](../../../../)

The game's how-to-play slides, shown as a dialog over the game. The slides are written in the admin panel, per
game and per language, and their long form can be html. A canvas cannot lay out html, so C# holds the data and
**the page draws the dialog**, through a JS bridge.

For a native Classic guide register UiSlotLayout.HowToPlayContent. It takes priority over slides and GameInstructions in practice and hosted games, including WebGL. The standalone viewer described below still handles HTML. See [Native How to Play](../SlotLayout/README.md#native-how-to-play).

*Describes package 1.0.140. Update this file with the code — and **README.html** beside it, which is the same
content laid out for a browser.*

The Classic slot menu applies the selected accent to the WebGL slide viewer and hides its scrollbar. The editor and local practice can show game-supplied text from UiSlotLayout.GameInstructions.

The navbar's **?** button opens it, with nothing else to wire up. From code it is one line:

```csharp
HowToPlay.Show();
```

> **Check it in a WebGL build, not in play mode.** There is no page to draw on in the editor, so `Show` logs how
> many slides it has and nothing opens. To try it without a server, see [Trying it](#trying-it).

## How the data arrives

| Direction | Event | Data |
| --- | --- | --- |
| Server → game | `ON_HOWTOPLAY` | `{ Slides: [...] }` for this game in the session's language, without the long form. |
| Game → server | `HOWTOPLAY` | `{}` asks for the list above. |
| Game → server | `HOWTOPLAY_CONTENT` | `{ Id }` asks for one slide's long form. |
| Server → game | `ON_HOWTOPLAY_CONTENT` | `{ Id, Content }` |

aggback puts `ON_HOWTOPLAY` in the init group **only for a player whose `howtoplay` setting is not 1**. So the list
may never come unasked, and `HowToPlay.Show` handles both cases:

1. The list has arrived: the dialog opens at once.
2. Nothing has been heard: it sends `HOWTOPLAY` and opens when the answer lands.

The list lands in `MainState.HowToPlay`, sorted by `SlideNumber`, and `Events.OnHowToPlay` fires. A long form is
asked for the first time the player presses **View more**, then written onto its slide, so it is not fetched twice.

`MainState.HowToPlay` is never null, because Unity builds a blank one at load. `Received` is what says the server
has answered.

## The dialog

`JSPlugins/HowToPlay.jslib` builds a native `<dialog>` and opens it with `showModal`, which puts it above the canvas
and makes the rest of the page inert. It holds the title, the slide, the pager when there is more than one slide,
and, on a row of its own below the pager, **View more / View less** when the slide has a long form. It always opens
on the first slide.

The player closes it with the cross, a press outside it, or Esc. Esc only works while focus is on the dialog: once
the player has clicked inside a slide, the keyboard belongs to the slide's frame.

### What a slide shows

The image, the title and the preview, then the long form if it is open.

| Field | Treated as |
| --- | --- |
| `Title` | Plain text. |
| `Preview` | Plain text, unless it starts with a tag. |
| `Content` | Html if `IsHtml` is set or it starts with a tag. Otherwise plain text with its line breaks kept. |

The test for a leading tag is the one the web front's slide makes, so a slide reads the same on both. Unlike the web
front, plain text here is **not** rendered as Markdown. `ExternalLink` is not shown, which the web front does not
do either.

### Why an iframe

> **Slide html runs in a sandbox with scripts off.** Each slide is written into an `<iframe>` whose `sandbox` has no
> `allow-scripts` or `allow-same-origin`, the way the admin panel previews the same html. A script in a slide does
> not run and cannot reach the player's session or the game. Styles and images in the slide still work, and cannot
> leak into the page.

Links open in a new tab, since the frame is not allowed to navigate the page: `allow-popups` and
`allow-popups-to-escape-sandbox` are the only two tokens set. The frame scrolls on its own.

## While it is open

**The game keeps running behind it.** It is covered, not paused, the same as a dialog on the web front. If something
should not run behind the dialog, listen to `HowToPlay.OnOpened` and `OnClosed`.

**The keyboard is taken from the game.** `WebGLInput.captureAllKeyboardInput` is switched off while the dialog is
up, so a space bar pressed while reading does not reach the game. It is switched back on when the dialog closes,
and the canvas is given focus again.

## On the navbar

`ENavbarButton.HowToPlay` is the **?** at the end of the default list. It stays on the bar until the server has said
the game has no slides, and then hides itself. It cannot wait for the list before showing, because the list may
only come when asked for.

> **Scenes saved before 1.0.132 do not get the button by themselves.** A bar's list is saved in the scene, so add a
> slot of kind **How To Play** at the end of it, with the caption `How to play`.

See [Ui Navbar](../Navbar/).

## From code

| | |
| --- | --- |
| `HowToPlay.Show()` | Opens the dialog, asking for the slides first if they have not arrived. |
| `HowToPlay.Close()` | Closes it. Also drops a pending open that is still waiting for its answer. |
| `HowToPlay.IsOpen` | Whether it is on screen. |
| `HowToPlay.IsKnownEmpty` | The server has answered and this game has no slides. |
| `HowToPlay.OnOpened`<br>`HowToPlay.OnClosed` | Fired however the dialog was opened or closed. |
| `Emitter.Inst.OnHowToPlay()` | Sends `HOWTOPLAY` yourself. |
| `Emitter.Inst.OnHowToPlayContent(id)` | Sends `HOWTOPLAY_CONTENT` yourself. |
| `StateManager.Inst.Events.OnHowToPlay`<br>`StateManager.Inst.Events.OnHowToPlayContent` | The packets arriving. |

## Words

The title, View more, View less and the close button's label are `how_to_play.title`, `how_to_play.view_more`,
`how_to_play.view_less` and `how_to_play.close`, in every locale. The dialog and the slide are laid out right to
left for Arabic, Urdu and Persian. See [Translations](../../Translations/).

## Trying it

Put **Ui How To Play Example** on anything in a scene with the FlappyManager prefab and make a WebGL build. It pushes
two sample slides through `Incoming.OnData`, the road a real packet takes. H opens the dialog, and so does the
navbar's **?**.

## Files

| File | |
| --- | --- |
| `HowToPlay.cs` | What the game calls: the state, the asking, and the keyboard. |
| `HowToPlayBridge.cs` | The named object the page's `SendMessage` is aimed at. Internal. |
| `UiHowToPlayExample.cs` | Two sample slides, without a server. |
| `../../JSPlugins/HowToPlay.jslib` | The dialog and the sandboxed frame. |
| `../../Dto/HowToPlayDto.cs` | The shapes on the wire. |
