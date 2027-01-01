using System;

namespace ProjectZ.Core
{
    /// <summary>
    /// Keeps somebody below a roof that is only something to look at. It cannot be solid itself, or there would
    /// be no room to stand on a table below it.
    /// </summary>
    public static class Headroom
    {
        /// <summary>How far below a roof the feet have to stay. Tables, crates and machines are low enough, walls are not.</summary>
        public const float Needed = 1.2f;

        /// <summary>What is left of one step.</summary>
        /// <param name="height">Of the feet now.</param>
        /// <param name="rise">How much the step goes up.</param>
        /// <param name="here">The highest place for feet here, or infinity below the open sky.</param>
        /// <param name="there">The same where the step ends.</param>
        /// <returns>How much it may go up, and whether it may go ahead.</returns>
        public static (float Rise, bool IsFree) Limit(float height, float rise, float here, float there)
        {
            const float tolerance = 0.01f;
            // Whoever got up there before this rule comes down by walking.
            if (height > here + tolerance) return (Math.Min(rise, 0f), true);
            // From outside against the edge of the roof.
            if (height + rise > there && height > there) return (rise, false);
            return (Math.Min(rise, Math.Max(0f, there - height)), true);
        }
    }
}
