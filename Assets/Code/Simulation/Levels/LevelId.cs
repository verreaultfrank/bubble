namespace Bubbling.Simulation.Levels
{
    /// <summary>A Level's place in the campaign: its Environment and its number, 1 to 6, within it (docs/level-framework.md, Structure).</summary>
    public readonly struct LevelId : System.IEquatable<LevelId>
    {
        /// <summary>The Levels in each Environment.</summary>
        public const int LevelsPerEnvironment = 6;

        /// <summary>The first Level of the campaign, Grass 1, which is always unlocked.</summary>
        public static readonly LevelId First = new LevelId(Environment.Grass, 1);

        /// <summary>Creates an id.</summary>
        public LevelId(Environment environment, int number)
        {
            Environment = environment;
            Number = number;
        }

        /// <summary>The Environment the Level belongs to; None for a dev test Level.</summary>
        public Environment Environment { get; }

        /// <summary>The Level's number within its Environment, 1 to 6.</summary>
        public int Number { get; }

        /// <summary>True when the id names one of the campaign's Levels; a dev test Level's id does not.</summary>
        public bool IsCampaignLevel => Environment >= Environment.Grass && Environment <= Environment.Final && Number >= 1 && Number <= LevelsPerEnvironment;

        /// <summary>
        /// The Level before this one in the linear unlock order: the previous number in the same Environment, or the previous Environment's
        /// Level 6. False for Grass 1 and for ids outside the campaign.
        /// </summary>
        public bool TryGetPrevious(out LevelId previous)
        {
            previous = default;
            if (!IsCampaignLevel || Equals(First))
            {
                return false;
            }

            previous = Number > 1 ? new LevelId(Environment, Number - 1) : new LevelId(Environment - 1, LevelsPerEnvironment);
            return true;
        }

        /// <inheritdoc />
        public bool Equals(LevelId other)
        {
            return Environment == other.Environment && Number == other.Number;
        }

        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            return obj is LevelId other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return ((int)Environment * 397) ^ Number;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return Environment + " " + Number;
        }
    }
}
