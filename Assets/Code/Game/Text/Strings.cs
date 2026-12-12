namespace Bubbling.Game.Text
{
    /// <summary>The Strings table: every player-facing string, so none is typed into a scene, prefab or other code.</summary>
    public static class Strings
    {
        /// <summary>The button that restarts a Level after the last Life is lost.</summary>
        public const string TryAgain = "Try again";

        /// <summary>The HUD's remaining-Bubbles counter; {0} is how many Bubbles are left on the Planet.</summary>
        public const string BubblesRemaining = "Bubbles: {0}";

        /// <summary>The title of the screen shown when the last Bubble is popped.</summary>
        public const string LevelCleared = "Level cleared!";

        /// <summary>The HUD's Lives counter; {0} is how many Lives the player has left.</summary>
        public const string Lives = "Lives: {0}";
    }
}
