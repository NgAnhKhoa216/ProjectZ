using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Finds something in front of a character that it can climb onto.</summary>
    public static class Ledge
    {
        /// <summary>Lower ones are walked over or jumped on.</summary>
        private const float MinHeight = 0.4f;

        private const float MaxSlope = 0.7f;
        private const float Clearance = 0.06f;

        // From the body axis. Several, because a window sill is thinner than one step.
        private static readonly float[] Distances = { 0.5f, 0.7f, 0.9f, 1.1f };

        /// <param name="body">The character. Its feet are at its position.</param>
        /// <param name="direction">Horizontal, with length 1.</param>
        /// <param name="maxHeight">Highest edge above the feet.</param>
        /// <param name="landing">Where the feet end up.</param>
        public static bool TryFind(CharacterController body, Vector3 direction, float maxHeight, out Vector3 landing)
        {
            Vector3 feet = body.transform.position;
            foreach (float distance in Distances)
            {
                Vector3 above = feet + direction * distance + Vector3.up * (maxHeight + Clearance);
                // The default mask skips characters. A ray that starts inside a high wall does not see it.
                if (!Physics.Raycast(above, Vector3.down, out RaycastHit top, maxHeight + Clearance - MinHeight,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (top.normal.y < MaxSlope) continue;

                landing = top.point + Vector3.up * Clearance;
                if (HasRoom(body, feet, landing, direction, distance)) return true;
            }

            landing = feet;
            return false;
        }

        /// <summary>Straight up and then over the edge, without hitting a wall or a ceiling.</summary>
        private static bool HasRoom(CharacterController body, Vector3 feet, Vector3 landing, Vector3 direction,
            float distance)
        {
            // Slimmer than the body, because it may already touch what it climbs.
            float radius = body.radius * 0.9f;
            float height = body.height * body.transform.lossyScale.y;
            Vector3 low = feet + Vector3.up * (radius + Clearance);
            Vector3 high = feet + Vector3.up * Mathf.Max(radius + Clearance, height - radius);
            Vector3 rise = Vector3.up * (landing.y - feet.y);
            return !Hits(low, high, Vector3.up, rise.y) && !Hits(low + rise, high + rise, direction, distance);

            bool Hits(Vector3 from, Vector3 to, Vector3 way, float length) => Physics.CapsuleCast(from, to, radius,
                way, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
