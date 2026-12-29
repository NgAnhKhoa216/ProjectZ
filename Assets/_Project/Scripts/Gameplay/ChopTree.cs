using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// A tree that an axe can fell. The host decides how much it takes, and every computer lets it fall by
    /// itself. A low stump stays.
    /// </summary>
    public sealed class ChopTree : MonoBehaviour
    {
        /// <summary>Normal strikes that it takes.</summary>
        private const int Strength = 6;
        private const float FallSeconds = 1.5f;
        private const float LieSeconds = 14f;
        private const float StumpHeight = 0.28f;

        /// <summary>How long a guest waits for the direction before the tree falls anywhere.</summary>
        private const float PatienceSeconds = 1f;
        private const float CrushDamage = 220f;
        private const int CharacterMask = 1 << 2;

        private static readonly List<ChopTree> Trees = new List<ChopTree>();
        private static readonly Collider[] Found = new Collider[32];

        private int strikes;
        private float toldAt = -1f;
        private Renderer look;

        /// <summary>Raised for every strike: the tree, where the strike went, and whether it falls now.</summary>
        public static event Action<ChopTree, Vector3, bool> Chopped;

        /// <summary>In the order of their places, so the same on every computer.</summary>
        public static IReadOnlyList<ChopTree> All => Trees;
        public int Number { get; private set; }
        public bool IsDown { get; private set; }

        /// <summary>The trunk and crown while it stands.</summary>
        public Renderer Look => look;
        public Vector3 Foot => GetComponent<BoxCollider>().bounds.center - Vector3.up * GetComponent<BoxCollider>().bounds.extents.y;

        /// <summary>Finds all trees of a town. Call when the scene starts.</summary>
        public static void FindAll(Transform world)
        {
            Trees.Clear();
            foreach (Transform part in world.Cast<Transform>().Where(part => part.name == "Tree")
                .OrderBy(part => part.position.x).ThenBy(part => part.position.z))
            {
                ChopTree tree = part.gameObject.AddComponent<ChopTree>();
                tree.look = part.GetComponentInChildren<Renderer>();
                tree.Number = Trees.Count;
                Trees.Add(tree);
            }
        }

        /// <summary>The nearest standing tree that somebody can strike, or null.</summary>
        public static ChopTree InFront(Vector3 feet, Vector3 forward, float range)
        {
            ChopTree nearest = null;
            foreach (ChopTree tree in Trees)
            {
                Vector3 way = tree.transform.position - feet;
                if (tree.IsDown || Mathf.Abs(way.y) > 2.5f) continue;
                way.y = 0f;
                if (way.magnitude > range || Vector3.Angle(forward, way) > 50f) continue;
                range = way.magnitude;
                nearest = tree;
            }

            return nearest;
        }

        /// <summary>An axe strikes it on the host. Returns whether it falls.</summary>
        /// <param name="power">1 for a normal strike.</param>
        /// <param name="way">From whoever strikes to the tree.</param>
        public bool Strike(int power, Vector3 way)
        {
            if (IsDown) return false;
            strikes += power;
            bool falls = strikes >= Strength;
            Show(way, falls, true);
            return falls;
        }

        /// <summary>Repeats what the host reports.</summary>
        public void ShowStrike(Vector3 way, bool falls)
        {
            if (!IsDown) Show(way, falls, false);
        }

        /// <summary>Copies from the host or a saved game that it is down.</summary>
        /// <param name="isOld">Whether that happened before this game started, so nobody sees it.</param>
        public void MirrorDown(bool isOld)
        {
            if (IsDown) return;
            if (isOld)
            {
                BecomeStump();
                look.enabled = false;
                return;
            }

            // The strike itself brings the direction, and can come a little later.
            if (toldAt < 0f) toldAt = Time.time;
            else if (Time.time - toldAt > PatienceSeconds) Show(Vector3.forward, true, false);
        }

        private void Show(Vector3 way, bool falls, bool isCrushing)
        {
            way.y = 0f;
            way = way.sqrMagnitude > 0.001f ? way.normalized : Vector3.forward;
            Trash.ThrowChips(Foot + Vector3.up * 0.9f - way * 0.3f, -way, look);
            Chopped?.Invoke(this, way, falls);
            if (!falls)
            {
                StartCoroutine(Shake(way));
                return;
            }

            BecomeStump();
            StartCoroutine(Fall(way, isCrushing));
        }

        private void BecomeStump()
        {
            Vector3 foot = Foot;
            IsDown = true;
            var shape = GetComponent<BoxCollider>();
            shape.center += Vector3.down * (shape.size.y - StumpHeight) / 2f;
            shape.size = new Vector3(shape.size.x, StumpHeight, shape.size.z);
            GameObject stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(stump.GetComponent<Collider>());
            stump.name = "Stump";
            stump.transform.SetParent(transform, true);
            stump.transform.position = foot + Vector3.up * StumpHeight / 2f;
            stump.transform.localScale = new Vector3(0.5f, StumpHeight / 2f, 0.5f);
            // The first material is the bark.
            stump.GetComponent<Renderer>().sharedMaterial = look.sharedMaterials[0];
        }

        private IEnumerator Shake(Vector3 way)
        {
            const float seconds = 0.35f, degrees = 1.6f;
            Quaternion upright = look.transform.rotation;
            Vector3 axis = Vector3.Cross(Vector3.up, way);
            for (float t = 0f; t < seconds && !IsDown; t += Time.deltaTime)
            {
                look.transform.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 45f) * degrees * (1f - t / seconds), axis) * upright;
                yield return null;
            }

            if (!IsDown) look.transform.rotation = upright;
        }

        private IEnumerator Fall(Vector3 way, bool isCrushing)
        {
            const float lying = 86f;
            Transform trunk = look.transform;
            Quaternion upright = trunk.rotation;
            Vector3 axis = Vector3.Cross(Vector3.up, way), foot = Foot;
            // Breaks off above the stump.
            Vector3 start = trunk.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / FallSeconds)
            {
                trunk.rotation = Quaternion.AngleAxis(lying * t * t * t, axis) * upright;
                trunk.position = start + Vector3.up * (StumpHeight * t);
                yield return null;
            }

            trunk.rotation = Quaternion.AngleAxis(lying, axis) * upright;
            Vector3 middle = foot + way * 2.8f;
            TopDownCamera.Shake(middle, 0.25f);
            if (isCrushing) Crush(middle, way);
            yield return new WaitForSeconds(LieSeconds);
            look.enabled = false;
        }

        private static void Crush(Vector3 middle, Vector3 way)
        {
            int count = Physics.OverlapBoxNonAlloc(middle + Vector3.up * 0.8f, new Vector3(1.1f, 0.8f, 2.6f), Found,
                Quaternion.LookRotation(way), CharacterMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Found[i].TryGetComponent(out ZombieController zombie)) zombie.TakeHit(CrushDamage, HitZone.Body);
            }
        }
    }
}
