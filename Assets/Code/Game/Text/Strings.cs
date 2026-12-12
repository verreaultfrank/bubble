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

        /// <summary>The HUD's pause button.</summary>
        public const string PauseButton = "II";

        /// <summary>The title of the pause menu.</summary>
        public const string Paused = "Paused";

        /// <summary>The pause menu button that continues the attempt.</summary>
        public const string Resume = "Resume";

        /// <summary>The pause menu button that leaves the Level for the Planet map.</summary>
        public const string BackToMap = "Back to map";

        /// <summary>The Planet map's Star total; {0} is the sum of the best Stars of every cleared Level.</summary>
        public const string StarTotal = "Stars: {0}";

        /// <summary>The sound toggle while sound effects are on.</summary>
        public const string SoundOn = "Sound: on";

        /// <summary>The sound toggle while sound effects are off.</summary>
        public const string SoundOff = "Sound: off";

        /// <summary>The music toggle while music is on.</summary>
        public const string MusicOn = "Music: on";

        /// <summary>The music toggle while music is off.</summary>
        public const string MusicOff = "Music: off";
    }
}
