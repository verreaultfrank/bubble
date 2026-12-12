namespace Bubbling.Simulation.Levels
{
    /// <summary>One check the Level validator failed: which asset, which check and why.</summary>
    public readonly struct LevelValidationFailure
    {
        /// <summary>Creates a failure.</summary>
        public LevelValidationFailure(string path, LevelCheck check, string message)
        {
            Path = path;
            Check = check;
            Message = message;
        }

        /// <summary>The asset path of the LevelDefinition or Level scene that failed.</summary>
        public string Path { get; }

        /// <summary>The check that failed.</summary>
        public LevelCheck Check { get; }

        /// <summary>What is wrong, for the Level designer.</summary>
        public string Message { get; }

        /// <inheritdoc />
        public override string ToString()
        {
            return Path + ": " + Check + ": " + Message;
        }
    }
}
