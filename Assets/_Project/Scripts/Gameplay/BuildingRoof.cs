using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// A roof or an upper floor. It hides, with everything on it, while the viewer is below it, or stands
    /// behind a high building. A hidden one still casts its shadow, so inside stays dark even by day.
    /// </summary>
    public sealed class BuildingRoof : MonoBehaviour
    {
        private const float StoreyHeight = 2.8f;

        /// <summary>From the lower side to just above the surface that things stand on.</summary>
        private const float Thickness = 0.3f;

        private static readonly List<BuildingRoof> All = new List<BuildingRoof>();

        // Shared, because they are only used within one call.
        private static readonly Collider[] Found = new Collider[512];
        private static readonly List<Renderer> Parts = new List<Renderer>();

        [SerializeField] private Transform viewer;

        private readonly List<Renderer> hidden = new List<Renderer>();
        private Renderer[] pieces;
        private Bounds bounds;
        private BuildingRoof lower;
        private bool isFloor;
        private bool isHidden;
        private float feetLimit = float.PositiveInfinity;
        private Transform view;

        private void Awake()
        {
            pieces = GetComponentsInChildren<Renderer>();
            bounds = pieces[0].bounds;
            foreach (Renderer piece in pieces) bounds.Encapsulate(piece.bounds);
        }

        /// <summary>For one that the game makes itself. Call right after it is created.</summary>
        /// <param name="hidesFor">Whoever is below it.</param>
        /// <param name="highestFeet">How high somebody can stand below one that is not solid.</param>
        public void Setup(Transform hidesFor, float highestFeet = float.PositiveInfinity)
        {
            viewer = hidesFor;
            feetLimit = highestFeet;
        }

        /// <summary>How high feet can be at a place, because of a roof that is not solid. Infinity where there is none.</summary>
        public static float FeetLimitAt(Vector3 position)
        {
            float lowest = float.PositiveInfinity;
            foreach (BuildingRoof building in All) if (building.feetLimit < lowest && building.IsWithin(position)) lowest = building.feetLimit;
            return lowest;
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        // All others have their size by now.
        private void Start()
        {
            view = Camera.main.transform;
            lower = FindLower();
            if (lower != null) lower.isFloor = true;
        }

        private void Update()
        {
            foreach (Renderer part in hidden)
            {
                if (part != null) part.forceRenderingOff = false;
            }

            hidden.Clear();
        }

        // After every floor has shown its things again. A zombie on the stairs belongs to two floors.
        private void LateUpdate()
        {
            bool wasHidden = isHidden;
            isHidden = ShouldHide();
            ShadowCastingMode mode = isHidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            if (isHidden != wasHidden) foreach (Renderer piece in pieces) piece.shadowCastingMode = mode;
            if (isHidden) HideWhatStandsOnIt();
        }

        // Nothing may float above a hidden floor, so all higher ones hide with it.
        private bool ShouldHide() =>
            Covers(viewer.position) || IsInTheWay() || (lower != null && lower.ShouldHide());

        /// <summary>Whether it stands between the camera and a viewer outside the building.</summary>
        private bool IsInTheWay()
        {
            if (IsWithin(viewer.position)) return false;
            Vector3 body = viewer.position + Vector3.up;
            Bounds storey = bounds;
            // With the walls that stand on it.
            if (isFloor) storey.Encapsulate(bounds.center + Vector3.up * (Thickness + StoreyHeight));
            return storey.IntersectRay(new Ray(body, view.position - body));
        }

        /// <summary>Walls, boxes, zombies and teammates on it would otherwise float above the viewer.</summary>
        private void HideWhatStandsOnIt()
        {
            const float margin = 0.05f;
            var half = new Vector3(bounds.extents.x - margin, StoreyHeight / 2f, bounds.extents.z - margin);
            var center = new Vector3(bounds.center.x, bounds.min.y + Thickness + half.y, bounds.center.z);
            int count = Physics.OverlapBoxNonAlloc(center, half, Found, Quaternion.identity, Physics.AllLayers);
            for (int i = 0; i < count; i++)
            {
                // Whoever is still on the stairs belongs to the floor below, even if the head is above this one.
                if (Found[i].bounds.min.y < bounds.min.y + Thickness / 2f) continue;
                Found[i].GetComponentsInChildren(Parts);
                foreach (Renderer part in Parts)
                {
                    part.forceRenderingOff = true;
                    hidden.Add(part);
                }
            }
        }

        /// <summary>Whether a place is on a floor or roof that is hidden at the moment.</summary>
        public static bool Hides(Vector3 position)
        {
            foreach (BuildingRoof building in All)
            {
                if (building.isHidden && position.y > building.bounds.min.y && building.IsWithin(position)) return true;
            }

            return false;
        }

        /// <summary>Whether rain that is seen falls there.</summary>
        /// <param name="position">Anywhere above or below the place.</param>
        /// <param name="top">Height of the roof that it falls on, or 0 for the ground.</param>
        public static bool IsOpenToSky(Vector3 position, out float top)
        {
            top = 0f;
            foreach (BuildingRoof building in All)
            {
                if (!building.IsWithin(position)) continue;
                if (building.isHidden) return false;
                top = Mathf.Max(top, building.bounds.max.y);
            }

            return true;
        }

        /// <summary>The outline of every building, once each.</summary>
        public static IEnumerable<Bounds> Buildings
        {
            get
            {
                foreach (BuildingRoof building in All)
                {
                    if (building.FindLower() == null) yield return building.bounds;
                }
            }
        }

        /// <summary>Size of the building around a place in square metres, or 0 outdoors.</summary>
        public static float AreaAround(Vector3 position)
        {
            foreach (BuildingRoof building in All)
            {
                if (building.Covers(position)) return building.bounds.size.x * building.bounds.size.z;
            }

            return 0f;
        }

        /// <summary>The next floor below in the same building, or null.</summary>
        private BuildingRoof FindLower()
        {
            BuildingRoof found = null;
            foreach (BuildingRoof other in All)
            {
                Vector3 offset = other.bounds.center - bounds.center;
                bool isSameBuilding = Mathf.Abs(offset.x) < 0.5f && Mathf.Abs(offset.z) < 0.5f;
                if (!isSameBuilding || offset.y > -0.5f) continue;
                if (found == null || other.bounds.center.y > found.bounds.center.y) found = other;
            }

            return found;
        }

        // From the knees, so that a small step or jolt at the edge of a floor does not hide it.
        private bool Covers(Vector3 position) => position.y + 0.5f < bounds.min.y && IsWithin(position);

        /// <summary>Whether a place is within the outline, at any height.</summary>
        private bool IsWithin(Vector3 position) =>
            position.x > bounds.min.x && position.x < bounds.max.x
            && position.z > bounds.min.z && position.z < bounds.max.z;
    }
}
