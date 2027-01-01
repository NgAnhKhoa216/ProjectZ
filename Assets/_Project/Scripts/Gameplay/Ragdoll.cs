using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// A zombie that a car has killed: its bones become loose, and it flies, rolls and stays lying somewhere. Every
    /// computer lets its own fly. The one of the host tells where the pockets are, and those of guests go there.
    /// </summary>
    internal sealed class Ragdoll : MonoBehaviour
    {
        // More at a time cost too much. The others fall over as they always did.
        private const int MaxActive = 12;
        private const float LongestSeconds = 6f, StillSeconds = 0.5f, StillMetres = 0.02f;

        /// <summary>For each bone: the one it hangs on, its middle and size from the joint, its weight, and how far it bends: its lower end back, ahead and aside. What stands on its joint leans the other way.</summary>
        private static readonly (Bone Parent, Vector3 Middle, Vector3 Size, float Mass, float Back, float Ahead, float Aside)[] Parts =
        {
            (Bone.Hips, new Vector3(0f, 0f, 0f), new Vector3(0.32f, 0.2f, 0.2f), 14f, 0f, 0f, 0f),
            (Bone.Hips, new Vector3(0f, 0.23f, 0f), new Vector3(0.36f, 0.4f, 0.21f), 18f, 45f, 20f, 20f),
            (Bone.Chest, new Vector3(0f, 0.14f, 0f), new Vector3(0.18f, 0.24f, 0.2f), 5f, 45f, 40f, 35f),
            (Bone.Chest, new Vector3(0f, -0.13f, 0f), new Vector3(0.1f, 0.28f, 0.1f), 3f, 60f, 150f, 75f),
            (Bone.ArmL, new Vector3(0f, -0.15f, 0f), new Vector3(0.08f, 0.28f, 0.08f), 2f, 2f, 130f, 5f),
            (Bone.Chest, new Vector3(0f, -0.13f, 0f), new Vector3(0.1f, 0.28f, 0.1f), 3f, 60f, 150f, 75f),
            (Bone.ArmR, new Vector3(0f, -0.15f, 0f), new Vector3(0.08f, 0.28f, 0.08f), 2f, 2f, 130f, 5f),
            (Bone.Hips, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.4f, 0.15f), 8f, 35f, 95f, 40f),
            (Bone.LegL, new Vector3(0f, -0.24f, 0.02f), new Vector3(0.11f, 0.44f, 0.14f), 4f, 125f, 2f, 4f),
            (Bone.Hips, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.4f, 0.15f), 8f, 35f, 95f, 40f),
            (Bone.LegR, new Vector3(0f, -0.24f, 0.02f), new Vector3(0.11f, 0.44f, 0.14f), 4f, 125f, 2f, 4f)
        };

        private static int active;
        private readonly Rigidbody[] bodies = new Rigidbody[Parts.Length];
        private readonly BoxCollider[] shapes = new BoxCollider[Parts.Length];
        private Transform owner;
        private bool isReplica;
        private bool isResting;
        private float age;
        private float still;
        private Vector3 before;

        /// <summary>Lets go of a body. Returns null when there are too many already.</summary>
        /// <param name="figure">Its bones. It no longer hangs on the owner afterwards.</param>
        /// <param name="owner">The zombie, which stays below the body.</param>
        /// <param name="velocity">Metres per second.</param>
        /// <param name="isReplica">Whether the owner moves by itself, because the host tells where it is.</param>
        public static Ragdoll Throw(Figure figure, Transform owner, Vector3 velocity, bool isReplica)
        {
            if (active >= MaxActive) return null;
            figure.transform.SetParent(null, true);
            var ragdoll = figure.gameObject.AddComponent<Ragdoll>();
            ragdoll.owner = owner;
            ragdoll.isReplica = isReplica;
            ragdoll.Loosen(figure, velocity);
            return ragdoll;
        }

        // Also without a town, where nobody else says so.
        private void Awake()
        {
            active++;
            Physics.IgnoreLayerCollision(LooseProp.DebrisLayer, 2);
        }

        private void OnDestroy()
        {
            if (!isResting) active--;
        }

        private void Loosen(Figure figure, Vector3 velocity)
        {
            const float lowest = 0.6f;
            transform.position += Vector3.up * 0.05f;
            float ground = owner.position.y + 0.05f;
            for (int i = 0; i < Parts.Length; i++)
            {
                Transform bone = figure.JointOf((Bone)i);
                // An arm or leg that it lost before.
                if (bone.lossyScale.x < 0.01f) continue;
                bone.gameObject.layer = LooseProp.DebrisLayer;
                shapes[i] = bone.gameObject.AddComponent<BoxCollider>();
                shapes[i].center = Parts[i].Middle;
                shapes[i].size = Parts[i].Size;
                for (int other = 0; other < i; other++) if (shapes[other] != null) Physics.IgnoreCollision(shapes[i], shapes[other]);
                bodies[i] = bone.gameObject.AddComponent<Rigidbody>();
                bodies[i].mass = Parts[i].Mass;
                bodies[i].interpolation = RigidbodyInterpolation.Interpolate;
                bodies[i].collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                if (i > 0) Hang(bone.gameObject.AddComponent<CharacterJoint>(), i);
            }

            // The bumper takes the legs along, and the rest turns over them.
            foreach (Rigidbody body in bodies)
            {
                if (body == null) continue;
                float share = body.transform.position.y - ground < lowest ? 1.15f : 0.85f;
                body.AddForce(velocity * share, ForceMode.VelocityChange);
                body.AddTorque(Random.insideUnitSphere * 5f, ForceMode.VelocityChange);
            }

            before = bodies[0].position;
        }

        private void Hang(CharacterJoint joint, int part)
        {
            joint.connectedBody = bodies[(int)Parts[part].Parent];
            joint.axis = Vector3.right;
            joint.swingAxis = Vector3.forward;
            // Bending ahead counts up here, and down in the poses.
            joint.lowTwistLimit = new SoftJointLimit { limit = -Parts[part].Back };
            joint.highTwistLimit = new SoftJointLimit { limit = Parts[part].Ahead };
            joint.swing1Limit = joint.swing2Limit = new SoftJointLimit { limit = Parts[part].Aside };
            joint.enableProjection = true;
            joint.enablePreprocessing = false;
        }

        private void FixedUpdate()
        {
            if (isResting) return;
            age += Time.deltaTime;
            Vector3 place = bodies[0].position;
            still = (place - before).magnitude < StillMetres ? still + Time.deltaTime : 0f;
            before = place;
            if (isReplica && owner != null)
            {
                // To where the host says that it lies, without flying past it.
                const float pull = 5f, near = 0.25f;
                Vector3 way = owner.position - place;
                way.y = 0f;
                if (way.magnitude > near) foreach (Rigidbody body in bodies) if (body != null) body.AddForce(way * pull, ForceMode.Acceleration);
            }

            if (still < StillSeconds && age < LongestSeconds) return;
            // From now on it is only something to look at.
            isResting = true;
            active--;
            foreach (Rigidbody body in bodies) if (body != null) body.isKinematic = true;
            foreach (BoxCollider shape in shapes) if (shape != null) shape.enabled = false;
        }

        private void LateUpdate()
        {
            if (owner != null && !isReplica && !isResting) owner.position = bodies[0].position + Vector3.down * 0.1f;
        }
    }
}
