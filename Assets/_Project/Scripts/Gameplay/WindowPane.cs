using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Glass in a window. Any hit breaks it for good, and so does climbing through. This object has a
    /// trigger to find it, and the solid glass is a child on the layer of the characters: shots hit it
    /// there, and zombies can still look through.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WindowPane : MonoBehaviour, IDamageable, IInteractable
    {
        /// <summary>From the middle of the wall to where somebody lets go of the window.</summary>
        private const float LandingDistance = 0.8f;

        private const float MaxDistance = 1.5f;
        private const float MaxSillHeight = 1.4f;

        /// <summary>From the floor to the glass, as the town is built.</summary>
        private const float SillHeight = 0.95f;

        /// <summary>From the middle of the glass to the floor at most.</summary>
        private const float MaxFloorHeight = 2.5f;

        // Keeps the shoulders inside the opening.
        private const float SideMargin = 0.45f;
        private const float BodyRadius = 0.45f;

        /// <summary>Strikes of a zombie that the glass takes.</summary>
        private const int Strikes = 3;

        /// <summary>Metres from the wall to where a zombie starts to climb.</summary>
        private const float ClimbDistance = 0.95f;

        private static readonly List<WindowPane> all = new List<WindowPane>();

        [SerializeField] private GameObject intact;
        [SerializeField] private GameObject broken;

        private bool isReplica;
        private int strikesTaken;
        private float freeAt;

        /// <summary>Every window of the open scene.</summary>
        public static IReadOnlyList<WindowPane> All => all;

        /// <summary>Raised with the place when the glass breaks.</summary>
        public event Action<Vector3> Smashed;

        /// <summary>Raised with the place when a zombie beats on the glass and it holds.</summary>
        public event Action<Vector3> Beaten;

        public bool IsBroken { get; private set; }
        public string Verb => IsBroken ? "Climb through" : null;
        public bool IsEmpty => false;
        public float Seconds => 0f;
        public bool IsUnaware => false;

        /// <summary>For one that the game makes itself. Call right after it is created.</summary>
        public void Setup(GameObject glass, GameObject shards)
        {
            intact = glass;
            broken = shards;
        }

        private void OnEnable() => all.Add(this);

        private void OnDisable() => all.Remove(this);

        /// <summary>From now on it only breaks when the host says so.</summary>
        public void BecomeReplica() => isReplica = true;

        /// <summary>Copies the host's window.</summary>
        /// <param name="isBroken">Whether its glass is out.</param>
        /// <param name="isOld">Whether that happened before this game started, so nobody hears it.</param>
        public void Mirror(bool isBroken, bool isOld = false)
        {
            if (isBroken && !IsBroken) Break(isOld);
        }

        public void TakeDamage(float amount) => Smash();

        // Climbing is a movement, which guests predict, so the character does that itself. Whole glass only
        // breaks by a weapon or a jump: this key is also for searching, and a slip would call zombies.
        public bool Interact(PlayerCharacter player) => true;

        public void Smash()
        {
            if (!isReplica && !IsBroken) Break(false);
        }

        /// <summary>A zombie strikes the glass, which holds for a few times.</summary>
        public void Beat()
        {
            if (IsBroken) return;
            if (++strikesTaken >= Strikes) Smash();
            else ShowBeat();
        }

        /// <summary>Lets everybody hear a strike that the glass took.</summary>
        public void ShowBeat() => Beaten?.Invoke(transform.position);

        /// <summary>Only one zombie at a time fits through. Returns false while another one is in it.</summary>
        public bool TryEnter(float seconds)
        {
            if (!IsBroken || Time.time < freeAt) return false;
            freeAt = Time.time + seconds;
            return true;
        }

        /// <summary>Both places on the floor from which a zombie can climb through.</summary>
        public void GetFloor(out Vector3 front, out Vector3 back)
        {
            float floor = -GetComponent<BoxCollider>().size.y / 2f - SillHeight;
            front = transform.TransformPoint(0f, floor, ClimbDistance);
            back = transform.TransformPoint(0f, floor, -ClimbDistance);
        }

        /// <summary>The window around a place, or null.</summary>
        public static WindowPane Near(Vector3 place)
        {
            foreach (WindowPane window in all)
            {
                Vector3 local = window.transform.InverseTransformPoint(place);
                if (Mathf.Abs(local.x) < 1f && Mathf.Abs(local.z) < 0.5f && Mathf.Abs(local.y) < MaxFloorHeight) return window;
            }

            return null;
        }

        /// <summary>The whole glass that a straight line goes through, or null.</summary>
        public static WindowPane Between(Vector3 from, Vector3 to)
        {
            foreach (WindowPane window in all)
            {
                if (window.IsBroken) continue;
                Vector3 a = window.transform.InverseTransformPoint(from), b = window.transform.InverseTransformPoint(to);
                if (a.z * b.z >= 0f) continue;
                Vector3 hit = Vector3.Lerp(a, b, a.z / (a.z - b.z));
                Vector3 size = window.GetComponent<BoxCollider>().size;
                if (Mathf.Abs(hit.x) <= size.x / 2f && Mathf.Abs(hit.y) <= size.y / 2f) return window;
            }

            return null;
        }

        /// <summary>Where the feet are after climbing out on the other side, still at the height of the sill.</summary>
        public bool TryGetOtherSide(Vector3 feet, out Vector3 landing)
        {
            var opening = GetComponent<BoxCollider>();
            Vector3 local = transform.InverseTransformPoint(feet);
            float sill = -opening.size.y / 2f;
            float side = local.z < 0f ? 1f : -1f;
            float room = Mathf.Max(0f, opening.size.x / 2f - SideMargin);
            landing = transform.TransformPoint(Mathf.Clamp(local.x, -room, room), sill + 0.06f, side * LandingDistance);
            float height = landing.y - feet.y;
            return Mathf.Abs(local.z) <= MaxDistance && height > 0f && height <= MaxSillHeight;
        }

        /// <summary>Breaks the glass at a place where somebody is about to stand, such as on the sill.</summary>
        public static void SmashAt(Vector3 feet)
        {
            foreach (WindowPane window in all)
            {
                // At the feet the glass may just have ended, so it looks a little higher.
                Vector3 local = window.transform.InverseTransformPoint(feet + Vector3.up * 0.5f);
                Vector3 size = window.GetComponent<BoxCollider>().size;
                if (Mathf.Abs(local.x) < size.x / 2f && Mathf.Abs(local.y) < size.y / 2f
                    && Mathf.Abs(local.z) < BodyRadius) window.Smash();
            }
        }

        private void Break(bool isSilent)
        {
            IsBroken = true;
            intact.SetActive(false);
            broken.SetActive(true);
            if (!isSilent) Smashed?.Invoke(transform.position);
        }
    }
}
