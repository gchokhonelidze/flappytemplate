using System;
using UnityEngine;

namespace FlappyTemplate
{
    /// <summary>One of a game's own settings beside the bet: a name, a value, and what - and + do. See
    /// <see cref="UiSlotLayout.AddStepper"/>.</summary>
    public class SlotStepper
    {
        /// <summary>A translation key, an English wording the translator knows, or a word of the game's own.</summary>
        public string Label;

        /// <summary>Asked for every frame, so there is nothing to tell the layout when it changes.</summary>
        public Func<string> Value;

        public Action Less;

        public Action More;

        /// <summary>The keys that press them, with their marks. None for none.</summary>
        public KeyCode LessKey = KeyCode.None;

        public KeyCode MoreKey = KeyCode.None;

        /// <summary>Null while it always can be.</summary>
        public Func<bool> CanLess;

        public Func<bool> CanMore;
    }
}
