using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// The joints of a person or an animal. It measures its own movement, so it walks the same way on
    /// the host's and on a guest's computer.
    /// </summary>
    public sealed class Figure : MonoBehaviour
    {
        /// <summary>How fast the joints follow a new pose. Higher is snappier.</summary>
        private const float FollowRate = 16f;

        /// <summary>How fast the steps follow a new direction.</summary>
        private const float SteerRate = 12f;

        /// <summary>A longer step in one frame means that it was put somewhere else.</summary>
        private const float MaxStep = 1f;

        [Tooltip("In the order of the Bone enum.")]
        [SerializeField] private Transform[] bones;
        [SerializeField] private Renderer skin;
        [SerializeField] private bool isAnimal;
        [SerializeField] private float thigh = 0.43f;
        [SerializeField] private float shin = 0.47f;

        private readonly BodyPose pose = new BodyPose();
        private Vector3 hipsAtRest;
        private Vector3 lastPosition;
        private float speed;
        private Vector3 velocity;
        private float phase;
        private float drop;
        private float weaponPitch;
        private float weaponYaw;
        private float weaponRoll;
        private bool isLying;

        public Renderer Skin => skin;
        public Transform RightHand => bones[(int)Bone.ForearmR];
        public Transform LeftHand => bones[(int)Bone.ForearmL];

        public Transform JointOf(Bone bone) => bones[(int)bone];

        /// <summary>Takes a part away with everything that hangs on it.</summary>
        public void Remove(Bone bone) => bones[(int)bone].localScale = Vector3.zero;

        /// <summary>Metres per second.</summary>
        public float Speed => speed;

        /// <summary>Where the weapon points, from the direction the character looks.</summary>
        public Quaternion WeaponTurn => Quaternion.Euler(weaponPitch, weaponYaw, 0f) * Quaternion.Euler(0f, 0f, weaponRoll);

        private void Awake()
        {
            hipsAtRest = bones[0].localPosition;
            lastPosition = transform.position;
            // Otherwise a whole horde would walk in step.
            phase = Random.Range(0f, 6f);
        }

        // The dead and sleepers have no collider, so a hidden floor does not find them.
        private void LateUpdate()
        {
            if (isLying) skin.forceRenderingOff = BuildingRoof.Hides(bones[0].position);
        }

        /// <summary>From now on something else moves the bones of a dead body.</summary>
        public void LetGo() => isLying = true;

        /// <summary>The speed and the step are filled in here.</summary>
        /// <param name="state">What it does.</param>
        /// <param name="deltaTime">Seconds since the last call.</param>
        public void Show(BodyState state, float deltaTime)
        {
            isLying = state.IsDead || state.IsSleeping;
            if (deltaTime <= 0f) return;
            Vector3 moved = transform.position - lastPosition;
            lastPosition = transform.position;
            moved.y = 0f;
            float share = 1f - Mathf.Exp(-FollowRate * deltaTime);
            if (moved.magnitude < MaxStep)
            {
                // Smoothed as a direction in the world, so that turning around goes through standing still.
                Vector3 now = state.IsDead ? Vector3.zero : moved / deltaTime;
                velocity = Vector3.Lerp(velocity, now, 1f - Mathf.Exp(-SteerRate * deltaTime));
                // The parent is the character. The figure itself can lie on the ground.
                state.Way = Vector3.SignedAngle(transform.parent.forward, velocity, Vector3.up);
                speed = velocity.magnitude;
                // The model of a large zombie is scaled, and so are its steps.
                float leg = (thigh + shin) * transform.lossyScale.x;
                phase = Mathf.Repeat(phase + BodyMotion.PhaseFor(moved.magnitude, speed, leg), Mathf.PI * 2f);
            }

            state.Speed = speed;
            state.Phase = phase;
            Take(state, share);
        }

        /// <summary>Shows a moment of a scene, whose speed and step are already known.</summary>
        public void ShowExactly(BodyState state)
        {
            isLying = false;
            lastPosition = transform.position;
            velocity = Vector3.zero;
            speed = 0f;
            Take(state, 1f - Mathf.Exp(-FollowRate * Time.deltaTime));
        }

        private void Take(in BodyState state, float share)
        {
            if (isAnimal) BodyMotion.PoseAnimal(pose, state, thigh, shin);
            else BodyMotion.PoseHuman(pose, state, thigh, shin);

            for (int i = 0; i < bones.Length; i++)
            {
                var wanted = Quaternion.Euler(pose.Angles[i * 3], pose.Angles[i * 3 + 1], pose.Angles[i * 3 + 2]);
                bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, wanted, share);
            }

            drop = Mathf.Lerp(drop, pose.HipsDrop, share);
            weaponPitch = Mathf.LerpAngle(weaponPitch, pose.WeaponPitch, share);
            weaponYaw = Mathf.LerpAngle(weaponYaw, pose.WeaponYaw, share);
            weaponRoll = Mathf.LerpAngle(weaponRoll, pose.WeaponRoll, share);
            bones[0].localPosition = hipsAtRest + Vector3.down * drop;
        }
    }
}
