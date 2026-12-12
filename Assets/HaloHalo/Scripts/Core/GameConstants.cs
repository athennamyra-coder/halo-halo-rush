namespace HaloHaloRush
{
    /// <summary>
    /// Game-wide names and text tokens that are set in one place.
    ///
    /// The player character is a boy named Nelar. Story text (phone messages, dialogue, banners) never types his
    /// name: it writes the {player} token, which is replaced at runtime by <see cref="PlayerName"/>. To rename the
    /// player, change <see cref="PlayerName"/> only.
    /// </summary>
    public static class GameConstants
    {
        /// <summary>The player character's name, shown wherever text contains {player}.</summary>
        public const string PlayerName = "Nelar";

        /// <summary>Write this in message / dialogue text where the player's name should appear.</summary>
        public const string PlayerToken = "{player}";

        /// <summary>Replaces {player} with <see cref="PlayerName"/>. Safe on null or empty text.</summary>
        public static string FillPlayer(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(PlayerToken, System.StringComparison.Ordinal) < 0) return text;
            return text.Replace(PlayerToken, PlayerName);
        }
    }
}
