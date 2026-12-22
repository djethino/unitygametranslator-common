namespace UnityGameTranslator.Common
{
    /// <summary>
    /// The studio behind the three products, and the two of its other programs that answer a question
    /// somebody has inside this one.
    ///
    /// They are named where that question comes up — a model too big for the card, a font with letters
    /// missing — in one line that says whose they are, and nowhere else: never a notification, a window
    /// that opens by itself, or a step on the way to something. A plain link, which counts nothing.
    /// </summary>
    public static class Studio
    {
        public const string Games = "https://asymptomatikgames.com";

        /// <summary>Everything the studio makes besides games.</summary>
        public const string Tools = "https://asymptomatik.com";

        /// <summary>Draws typefaces. Its free edition opens a font, shows what a language lacks in it, and exports.</summary>
        public const string Fontazol = Tools + "/fontazol";

        /// <summary>Manages, quantizes and fine-tunes local models. Free.</summary>
        public const string Llemurazol = Tools + "/llemurazol";
    }
}
