#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace FlappyTemplate
{
    /// <summary>ON_HOWTOPLAY: the game's slides in the player's language.</summary>
    [Serializable]
    public class HowToPlayDto
    {
        public List<HowToPlaySlideDto> Slides = new();

        // Whether the server has answered at all. Unity builds a blank instance of this at load, so neither
        // null nor an empty list can say so - and the two mean different things here: nothing heard yet is a
        // reason to ask, an empty list from the server is a game with no slides. Never on the wire.
        [JsonIgnore]
        [NonSerialized]
        public bool Received;
    }

    /// <summary>One slide. The listing leaves the long form out, and <see cref="HasContent"/> says whether
    /// there is any to ask for with HOWTOPLAY_CONTENT.</summary>
    [Serializable]
    public class HowToPlaySlideDto
    {
        public long Id;
        public int SlideNumber;
        public string? Title;
        public string? ImageUrl;
        public string? ExternalLink;
        public string Preview = string.Empty;

        // Says how to treat Content, not Preview.
        public bool IsHtml;
        public bool HasContent;

        // Null or empty until ON_HOWTOPLAY_CONTENT has filled it in.
        public string? Content;
    }

    /// <summary>ON_HOWTOPLAY_CONTENT: the long form of one slide.</summary>
    [Serializable]
    public class HowToPlayContentDto
    {
        public long Id;
        public string? Content;
    }
}
