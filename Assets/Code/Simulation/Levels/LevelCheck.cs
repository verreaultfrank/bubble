namespace Bubbling.Simulation.Levels
{
    /// <summary>The Level validator's checks (docs/architecture.md, Levels).</summary>
    public enum LevelCheck
    {
        /// <summary>The Level has Bubbles, and each can be cleared with a finite number of pops, counting splits.</summary>
        FiniteBubbles,

        /// <summary>Every Bubble spawn is far enough from the player start.</summary>
        SpawnsClearOfPlayer,

        /// <summary>The Loadout the Level allows can pop every Bubble and outrun it.</summary>
        WinnableLoadout,

        /// <summary>Each LevelDefinition and its Level scene are paired, in the same folder.</summary>
        SceneAssetPairing,

        /// <summary>The Level has a Fast-run target, so it has a Par time and the third Star can be earned.</summary>
        ParTime,

        /// <summary>A player who never moves is not touched by any Bubble in the Level's first 8 s.</summary>
        StillPlayerUntouched,

        /// <summary>The Level names an Environment and a number 1 to 6, and no other LevelDefinition has the same LevelId.</summary>
        CampaignId,

        /// <summary>The player start is not on blocking Relief, and no Bubble spawn is turned back by blocking Relief on its first tick.</summary>
        SpawnsClearOfRelief,
    }
}
