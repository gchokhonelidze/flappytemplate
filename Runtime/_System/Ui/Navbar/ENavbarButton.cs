namespace FlappyTemplate
{
    /// <summary>What a button in the navbar does, and which glyph it is drawn with.</summary>
    // The kind is the whole of what a slot knows about itself: the bar looks up what to draw and what to do
    // from it, so adding a button to the bar is adding a value here and the cases that go with it - a glyph in
    // UiNavbarIcons.Draw with its name in Prefix beside it, and one in UiNavbar.Press. A button that opens a
    // window of its own also wants a slot for it, a resolve property, and a case in UiNavbar.Active so the
    // button lights while it is open.
    public enum ENavbarButton
    {
        /// <summary>Leaves the game for <see cref="SystemDto.ReturnUrl"/>, taking the whole page with it
        /// rather than the frame the build is drawn in. Hides itself while the server has sent no such
        /// address - see <see cref="Navigator"/>.</summary>
        Home,

        /// <summary>Opens the statistics window, or closes it again.</summary>
        Statistics,

        /// <summary>Opens the fairness window, or closes it again.</summary>
        Fairness,

        /// <summary>Opens the hotkeys window, or closes it again: which keys are bound to what, and the switch
        /// that turns them on. See <see cref="Hotkeys"/>.</summary>
        Hotkeys,

        /// <summary>Opens the sound window, or closes it again: a switch and a volume for effects, and the
        /// same pair for the music. See <see cref="Sounds"/>.</summary>
        Sound,

        /// <summary>Nothing of its own: an empty button that fires <see cref="UiNavbar.OnPressed"/> and the
        /// slot's own event, for whatever the game wants in the row.</summary>
        Custom,

        // After Custom rather than beside the other built-in kinds: a scene stores a slot's kind as a number,
        // so a value put in front of Custom would turn every game's own button into this one.

        /// <summary>Opens the how-to-play dialog the page draws over the canvas. Hides itself once the server
        /// has said this game has no slides - see <see cref="HowToPlay"/>.</summary>
        HowToPlay,
    }
}
