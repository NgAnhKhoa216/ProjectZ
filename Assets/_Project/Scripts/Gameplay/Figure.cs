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

        /// <summary>How fast the legs follow a new direction.</summary>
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
        private readonly float[] shown = new float[BodyPose.BoneCount * 3];
        private Vector3 hipsAtRest;
        private Vector3 lastPosition;
        private float speed;
        private float way;
        private Vector3 velocity;
        private bool isBackward;
        private float phase;
        private float drop;
        private float weaponPitch;
        private float weaponYaw;
        private bool isDead;

        public Renderer Skin => skin;
        public Transform RightHand => bones[(int)Bone.ForearmR];
        public Transform LeftHand => bones[(int)Bone.ForearmL];

        /// <summary>Metres per second. Negative is backward.</summary>
        public float Speed => speed;

        /// <summary>Where the weapon points, from the direction the character looks.</summary>
        public Quaternion WeaponTurn => Quaternion.Euler(weaponPitch, weaponYaw, 0f);

        private void Awake()
        {
            hipsAtRest = bones[0].localPosition;
            lastPosition = transform.position;
            // Otherwise a whole horde would walk in step.
            phase = Random.Range(0f, 6f);
        }

        // The dead have no collider, so a hidden floor does not find them.
        private void LateUpdate()
        {
            if (isDead) skin.forceRenderingOff = BuildingRoof.Hides(transform.position);
        }

        /// <summary>Call once per frame. The speed and the step are filled in here.</summary>
        public void Show(BodyState state)
        {
            isDead = state.IsDead;
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;
            Vector3 moved = transform.position - lastPosition;
            lastPosition = transform.position;
            moved.y = 0f;
            float share = 1f - Mathf.Exp(-FollowRate * deltaTime);
            if (moved.magnitude < MaxStep)
            {
                // Smoothed as a direction in the world, so that a new one turns the legs instead of swapping them.
                Vector3 now = state.IsDead ? Vector3.zero : moved / deltaTime;
                velocity = Vector3.Lerp(velocity, now, 1f - Mathf.Exp(-SteerRate * deltaTime));
                // The parent is the character. The figure itself can lie on the ground.
                float angle = Vector3.SignedAngle(transform.parent.forward, velocity, Vector3.up);
                // The gap keeps it from changing all the time on the way to one side.
                isBackward = Mathf.Abs(angle) > (isBackward ? 80f : 110f);
                float direction = isBackward ? -1f : 1f;
                way = Mathf.LerpAngle(way, isBackward ? Mathf.DeltaAngle(180f, angle) : angle, share);
                speed = velocity.magnitude * direction;
                // The model of a large zombie is scaled, and so are its steps.
                float leg = (thigh + shin) * transform.lossyScale.x;
                phase = Mathf.Repeat(phase + BodyMotion.PhaseFor(moved.magnitude * direction, speed, leg), Mathf.PI * 2f);
            }

            state.Speed = speed;
            state.Way = Mathf.DeltaAngle(0f, way);
            state.Phase = phase;
            if (isAnimal) BodyMotion.PoseAnimal(pose, state, thigh, shin);
            else BodyMotion.PoseHuman(pose, state, thigh, shin);

            for (int i = 0; i < shown.Length; i++) shown[i] = Mathf.LerpAngle(shown[i], pose.Angles[i], share);
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].localRotation = Quaternion.Euler(shown[i * 3], shown[i * 3 + 1], shown[i * 3 + 2]);
            }

            drop = Mathf.Lerp(drop, pose.HipsDrop, share);
            weaponPitch = Mathf.LerpAngle(weaponPitch, pose.WeaponPitch, share);
            weaponYaw = Mathf.LerpAngle(weaponYaw, pose.WeaponYaw, share);
            bones[0].localPosition = hipsAtRest + Vector3.down * drop;
        }
    }
}
