namespace FlappyTemplate
{
    /// <summary>The shapes of screen a <see cref="UiSlotLayout"/> is arranged for. Picked from the screen, never by a game: the
    /// same screen gives the same arrangement in every game.</summary>
    public enum ESlotShape
    {
        /// <summary>A desktop, or a tablet: one bar in the middle of the bottom.</summary>
        Row,

        /// <summary>A phone held upright: Play between the menu and Auto, and the balance and the bet under them.</summary>
        Stack,

        /// <summary>A phone on its side: the same bar as a desktop's.</summary>
        Side,
    }
}
