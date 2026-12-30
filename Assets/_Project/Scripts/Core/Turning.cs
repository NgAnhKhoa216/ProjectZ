using System;

namespace ProjectZ.Core
{
    /// <summary>
    /// Turns somebody towards the pointer. With the pointer right on top of them its direction changes all the time,
    /// so they look where they walk instead, or do not turn at all. Without this they spin around.
    /// </summary>
    public static class Turning
    {
        /// <summary>Metres around the body in which the pointer gives no direction.</summary>
        public const float DeadZone = 0.9f;

        /// <summary>Degrees per second for each degree that is left, so that the turn ends softly.</summary>
        private const float Eagerness = 9f;

        /// <summary>The new yaw in degrees. 0 looks along z, and 90 along x.</summary>
        /// <param name="yaw">The present one.</param>
        /// <param name="aimX">From the body to the pointer, in metres.</param>
        /// <param name="aimZ">See aimX.</param>
        /// <param name="moveX">Where it walks. 0 while standing.</param>
        /// <param name="moveZ">See moveX.</param>
        /// <param name="maxPerSecond">Degrees.</param>
        /// <param name="deltaTime">Seconds.</param>
        public static float Next(float yaw, float aimX, float aimZ, float moveX, float moveZ, float maxPerSecond, float deltaTime)
        {
            bool isTooNear = aimX * aimX + aimZ * aimZ < DeadZone * DeadZone;
            float x = isTooNear ? moveX : aimX, z = isTooNear ? moveZ : aimZ;
            if (x * x + z * z < 0.0001f) return yaw;
            double wanted = Math.Atan2(x, z) * 180.0 / Math.PI;
            double left = (wanted - yaw) % 360.0;
            if (left > 180.0) left -= 360.0;
            else if (left < -180.0) left += 360.0;
            double step = Math.Min(Math.Abs(left), Math.Min(maxPerSecond, Math.Abs(left) * Eagerness + 20.0) * deltaTime);
            return yaw + (float)(Math.Sign(left) * step);
        }
    }
}
