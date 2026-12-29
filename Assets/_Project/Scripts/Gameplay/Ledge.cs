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
        private static readonly float[] Distances = { 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1f, 1.1f, 1.2f };

        // From the middle of a fence to where the feet land.
        private static readonly float[] FarDistances = { 0.7f, 0.85f, 1f };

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

        /// <summary>The ground on the other side of something thin that was found with TryFind.</summary>
        public static bool TryFindFarSide(CharacterController body, Vector3 edge, Vector3 direction, out Vector3 landing)
        {
            foreach (float distance in FarDistances)
            {
                Vector3 above = edge + direction * distance;
                if (!TryFindFloor(body, above, out landing)) continue;
                if (HasRoom(body, edge, above, direction, distance)) return true;
            }

            landing = edge;
            return false;
        }

        /// <summary>The floor below a place, if there is room to stand and it is clearly lower.</summary>
        public static bool TryFindFloor(CharacterController body, Vector3 above, out Vector3 floor)
        {
            // Not further down than the edge was up, or somebody would step out of the second storey.
            const float maxDrop = 1.9f;
            floor = above;
            if (!Physics.Raycast(above + Vector3.up * Clearance, Vector3.down, out RaycastHit ground, maxDrop,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            if (ground.normal.y < MaxSlope || above.y - ground.point.y < MinHeight) return false;
            floor = ground.point + Vector3.up * 0.02f;
            float radius = body.radius * 0.9f;
            Vector3 low = floor + Vector3.up * (radius + Clearance);
            return !Physics.CheckCapsule(low, low + Vector3.up * (body.height * body.transform.lossyScale.y - radius * 2f - Clearance),
                radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Straight up and then over the edge, without hitting a wall or a ceiling.</summary>
        public static bool HasRoom(CharacterController body, Vector3 feet, Vector3 landing, Vector3 direction,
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
