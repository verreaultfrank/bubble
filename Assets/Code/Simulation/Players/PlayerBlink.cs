namespace Bubbling.Simulation.Players
{
    /// <summary>
    /// The player's invulnerability blink (#147): phases of <see cref="PhaseTicks"/> ticks alternate the normal look with the Toon
    /// shader's flash, starting normal and ending normal, so the player is never hidden while invulnerable.
    /// </summary>
    public static class PlayerBlink
    {
        /// <summary>Each blink phase lasts this many ticks: 5 blinks a second at 60 Hz.</summary>
        public const int PhaseTicks = 6;

        /// <summary>The <c>_FlashAmount</c> of a flash phase (<c>BubbleKitBuilder.BlinkFlashAmount</c>, #51).</summary>
        public const float FlashAmount = 0.65f;

        /// <summary>The flash amount to show with <paramref name="invulnerableTicksLeft"/> ticks of invulnerability left: 0 or <see cref="FlashAmount"/>.</summary>
        public static float FlashFor(int invulnerableTicksLeft)
        {
            bool flash = invulnerableTicksLeft > 0 && (invulnerableTicksLeft / PhaseTicks) % 2 == 1;
            return flash ? FlashAmount : 0f;
        }
    }
}
