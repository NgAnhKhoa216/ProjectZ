using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Shows what a zombie or an animal does. A warm tint marks a wind-up, so it can be dodged.</summary>
    [RequireComponent(typeof(ZombieController))]
    public sealed class ZombieView : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Transform body;
        [SerializeField] private Figure figure;

        [Tooltip("One is chosen by the number of the zombie, so that everybody in co-op sees the same.")]
        [SerializeField] private Material[] outfits;

        [Tooltip("One for each outfit.")]
        [SerializeField] private Mesh[] bodies;
        [SerializeField] private Color windup = new Color(1f, 0.62f, 0.42f);
        [SerializeField] private Color hit = new Color(2.2f, 2f, 1.8f);
        [SerializeField] private float hitFlashSeconds = 0.08f;

        [Tooltip("How the body lies when dead. An animal falls on its side.")]
        [SerializeField] private Vector3 deadAngles = new Vector3(-90f, 0f, 0f);

        [SerializeField, Min(0.05f)] private float fallSeconds = 0.45f;

        [Tooltip("Half the thickness of the body, which would otherwise sink into the ground.")]
        [SerializeField, Min(0f)] private float lyingHeight = 0.13f;

        private ZombieController zombie;
        private MaterialPropertyBlock block;
        private const float FlinchSeconds = 0.28f;
        private const int CrowdSize = 30;

        private static int countedFrame;
        private static int counting;
        private static int visible;
        private float unseen;
        private float climbed;

        private float flashLeft;
        private float flinch;
        private float fallen;
        private bool fallsForward;
        private Ragdoll ragdoll;

        private void Start()
        {
            zombie = GetComponent<ZombieController>();
            block = new MaterialPropertyBlock();
            figure.Skin.sharedMaterial = outfits[zombie.Id % outfits.Length];
            ((SkinnedMeshRenderer)figure.Skin).sharedMesh = bodies[zombie.Id % bodies.Length];
            // An animal falls on its side, and a zombie on its back or first on its knees.
            fallsForward = zombie.Kind == CreatureKind.Zombie && deadAngles.x != 0f && zombie.Id % 3 != 1;
            zombie.LostPart += OnLostPart;
            // A guest can meet it when that has already happened.
            if (zombie.Limbs.Lost != LostParts.None) OnLostPart(zombie.Limbs.Lost);
            zombie.Brain.StateChanged += OnStateChanged;
            zombie.Health.Damaged += OnDamaged;
        }

        private void LateUpdate()
        {
            bool isDead = zombie.Health.IsDead;
            if (zombie.IsBurning && charred < 1f)
            {
                charred = Mathf.Min(1f, charred + Time.deltaTime / SecondsToChar);
                Paint();
            }

            flinch = Mathf.Max(0f, flinch - Time.deltaTime / FlinchSeconds);
            climbed = zombie.Brain.State == ZombieState.Climbing ? climbed + Time.deltaTime / WindowDive.Seconds : 0f;
            Dive();
            // Behind the back of the player it is only heard.
            bool isSeen = isDead || Sight.Sees(transform.position);
            if (figure.Skin.enabled != isSeen) figure.Skin.enabled = isSeen;

            if (ragdoll != null)
            {
                flashLeft -= Time.deltaTime;
                if (flashLeft <= 0f) Paint();
                return;
            }

            // It lies still after the fall, so nothing needs to be calculated any more.
            if (isDead && fallen >= 1f && flashLeft <= 0f) return;
            if (isDead) Fall();
            // Nobody sees how it walks. The dead still need their last pose.
            else if (!figure.Skin.isVisible) return;
            unseen += Time.deltaTime;
            // In a crowd each moves only in every second or third frame, which nobody notices.
            if (!isDead && flashLeft <= 0f && (Time.frameCount + zombie.Id) % (1 + Mathf.Min(2, CountVisible() / CrowdSize)) != 0) return;
            figure.Show(new BodyState
            {
                // An animal lowers its head for a charge.
                Rise = dive.Rise,
                Arms = dive.Rise > 0f ? ArmPose.Drag : zombie.IsAnimal && zombie.Brain.State == ZombieState.Staggered ? ArmPose.Slam : PickArms(zombie.Brain.State),
                IsCrouching = zombie.IsAmbusher && zombie.Brain.State != ZombieState.Windup && zombie.Brain.State != ZombieState.Recover,
                IsUndead = zombie.Kind == CreatureKind.Zombie,
                IsDead = isDead,
                FallsForward = fallsForward || zombie.Limbs.IsCrawling,
                Dying = fallen,
                IsCrawling = zombie.Limbs.IsCrawling,
                Climb = climbed,
                Variant = zombie.Id,
                Flinch = flinch,
                Time = Time.time + zombie.Id
            }, unseen);
            unseen = 0f;

            if (flashLeft <= 0f) return;
            flashLeft -= Time.deltaTime;
            if (flashLeft <= 0f) Paint();
        }

        /// <summary>How many were on the screen in the last frame. Every one of them calls this once per frame.</summary>
        private static int CountVisible()
        {
            if (countedFrame != Time.frameCount)
            {
                countedFrame = Time.frameCount;
                visible = counting;
                counting = 0;
            }

            counting++;
            return visible;
        }

        private static ArmPose PickArms(ZombieState state)
        {
            switch (state)
            {
                case ZombieState.Chase: return ArmPose.Reach;
                case ZombieState.Windup: return ArmPose.Raise;
                case ZombieState.Recover: return ArmPose.Slam;
                case ZombieState.Staggered: return ArmPose.Stagger;
                case ZombieState.Climbing: return ArmPose.Dive;
                default: return ArmPose.Relaxed;
            }
        }

        private DivePose dive;
        private bool isTipped;

        /// <summary>Tips the whole body over on its way through a window.</summary>
        private void Dive()
        {
            const float hip = 0.9f;
            bool isDiving = zombie.Brain.State == ZombieState.Climbing && !zombie.Health.IsDead;
            dive = isDiving ? WindowDive.At(climbed) : default;
            if (!isDiving)
            {
                if (isTipped && !zombie.Health.IsDead) (body.localPosition, body.localRotation) = (Vector3.zero, Quaternion.identity);
                isTipped = false;
                return;
            }

            isTipped = true;
            Quaternion turn = Quaternion.Euler(dive.Pitch, 0f, 0f);
            // While it falls the hips are above the place of the zombie, and while it gets up the feet go there.
            float back = dive.Rise > 0f ? GettingUp.Root(false, dive.Rise).Back : hip * Mathf.Sin(dive.Pitch * Mathf.Deg2Rad);
            (body.localPosition, body.localRotation) = (new Vector3(0f, dive.Height - hip * Mathf.Cos(dive.Pitch * Mathf.Deg2Rad), -back), turn);
        }

        private void Fall()
        {
            const float forwardFactor = 2.4f;
            bool isForward = fallsForward || zombie.Limbs.IsCrawling;
            fallen = Mathf.Min(1f, fallen + Time.deltaTime / (fallSeconds * (isForward ? forwardFactor : 1f)));
            // Slowly at first, like something that tips over.
            float share = fallen * fallen;
            Quaternion lying = Quaternion.Slerp(Quaternion.identity, TownView.LieAt(transform.position, transform.eulerAngles.y), share);
            body.localRotation = lying;
            // Its bones do the falling.
            if (isForward) return;
            body.localRotation = lying * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(deadAngles), share);
            body.localPosition = Vector3.up * (lyingHeight * share);
        }

        private void OnLostPart(LostParts lost)
        {
            var skin = (SkinnedMeshRenderer)figure.Skin;
            if ((lost & LostParts.Head) != 0) figure.Remove(Bone.Head);
            Tear(LostParts.LeftArm, Bone.ArmL);
            Tear(LostParts.RightArm, Bone.ArmR);
            Tear(LostParts.LeftLeg, Bone.LegL);
            Tear(LostParts.RightLeg, Bone.LegR);

            void Tear(LostParts part, Bone bone)
            {
                if ((lost & part) == 0) return;
                Transform joint = figure.JointOf(bone);
                Gib.Throw(skin, joint, bone, (joint.position - transform.position).normalized);
                figure.Remove(bone);
            }
        }

        // It hangs on nothing any more.
        private void OnDestroy()
        {
            if (ragdoll != null) Destroy(ragdoll.gameObject);
        }

        private void OnDamaged(float amount)
        {
            // Fire takes a little all the time.
            if (amount < 1f) return;
            flashLeft = hitFlashSeconds;
            flinch = 1f;
            Paint();
        }

        private void OnStateChanged(ZombieState from, ZombieState to)
        {
            // Nothing is left of it. The blood does the rest.
            if (to == ZombieState.Dead && zombie.BurstRange > 0f) body.gameObject.SetActive(false);
            else if (to == ZombieState.Dead && zombie.Ram != Vector3.zero && !zombie.IsAnimal)
            {
                ragdoll = Ragdoll.Throw(figure, transform, zombie.Ram, zombie.IsReplica);
                if (ragdoll != null) figure.LetGo();
            }

            Paint();
        }

        /// <summary>From 0 to 1, how black the fire has made it.</summary>
        private float charred;
        private const float SecondsToChar = 7f;

        private void Paint()
        {
            bool isWindup = zombie.Brain.State == ZombieState.Windup;
            if (flashLeft <= 0f && !isWindup && charred > 0f)
            {
                block.SetColor(BaseColor, Color.Lerp(Color.white, new Color(0.1f, 0.085f, 0.075f), charred));
                figure.Skin.SetPropertyBlock(block);
                return;
            }

            if (flashLeft <= 0f && !isWindup)
            {
                // Without a block of its own it is drawn together with the others, which is faster.
                figure.Skin.SetPropertyBlock(null);
                return;
            }

            block.SetColor(BaseColor, flashLeft > 0f ? hit : windup);
            figure.Skin.SetPropertyBlock(block);
        }
    }
}
