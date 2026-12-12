#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace Bubbling.Simulation.Dev
{
    /// <summary>The dev overlay's shortcuts into a Level attempt. Compiled only into the Editor and Development builds.</summary>
    public static class DevCommands
    {
        /// <summary>
        /// Pops Bubbles one by one, as the Rope would, until the Level is cleared; returns how many pops it took. The events land in the
        /// attempt's current events, so the caller reacts to Level cleared as it does after a Step. Does nothing once the attempt is over.
        /// </summary>
        public static int PopAll(LevelSimulation simulation)
        {
            if (simulation.IsCleared || simulation.IsFailed)
            {
                return 0;
            }

            int pops = 0;
            while (!simulation.IsCleared)
            {
                simulation.PopBubble(0);
                pops++;
            }

            return pops;
        }
    }
}
#endif
