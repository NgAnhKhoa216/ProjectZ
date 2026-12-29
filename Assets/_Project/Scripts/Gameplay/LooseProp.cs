using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// A lamp, bin, hydrant or grave stone that a car can knock over. After that it is only something to
    /// look at: every computer lets its own fly, and nobody bumps into it any more.
    /// shortcut: they stand again after loading, save them when somebody misses that.
    /// </summary>
    public sealed class LooseProp : MonoBehaviour
    {
        /// <summary>Lies around and touches the ground, but no character and no car.</summary>
        public const int DebrisLayer = 8;
        private const int CharacterLayer = 2;

        private static readonly Dictionary<string, float> Weights = new Dictionary<string, float>
        {
            { "Lamp", 90f }, { "Bin", 14f }, { "Hydrant", 60f }, { "Grave", 120f }
        };

        private static readonly List<LooseProp> All = new List<LooseProp>();

        /// <summary>Raised with the number of the prop and the speed that it got.</summary>
        public static event Action<LooseProp, Vector3> Knocked;

        /// <summary>The same on every computer, because they are sorted by place.</summary>
        public int Number { get; private set; }
        public bool IsDown { get; private set; }

        /// <summary>Finds everything that can fall in a town. Call when the scene starts.</summary>
        public static void FindAll(Transform world)
        {
            All.Clear();
            Physics.IgnoreLayerCollision(DebrisLayer, CharacterLayer);
            foreach (Transform part in world.Cast<Transform>().Where(part => Weights.ContainsKey(part.name))
                .OrderBy(part => part.position.x).ThenBy(part => part.position.z))
            {
                LooseProp prop = part.gameObject.AddComponent<LooseProp>();
                prop.Number = All.Count;
                All.Add(prop);
            }
        }

        /// <summary>Repeats what happened on the host.</summary>
        public static void Knock(int number, Vector3 velocity)
        {
            if (number < All.Count) All[number].Knock(velocity);
        }

        /// <summary>A car drives into it.</summary>
        public void Knock(Vector3 velocity)
        {
            if (IsDown) return;
            IsDown = true;
            gameObject.layer = DebrisLayer;
            var body = gameObject.AddComponent<Rigidbody>();
            float weight = Weights[name];
            body.mass = weight;
            // Light things fly, and heavy ones only fall over.
            float share = Mathf.Lerp(0.95f, 0.35f, weight / 120f);
            body.AddForce(velocity * share + Vector3.up * (velocity.magnitude * share * 0.35f), ForceMode.VelocityChange);
            if (name == "Bin") Trash.Throw(transform.position, velocity, GetComponentInChildren<Renderer>());
            Vector3 aside = Vector3.Cross(Vector3.up, velocity.normalized);
            body.AddTorque(aside * Mathf.Lerp(9f, 1.6f, weight / 120f) + UnityEngine.Random.insideUnitSphere * share * 3f, ForceMode.VelocityChange);
            Knocked?.Invoke(this, velocity);
        }
    }
}
