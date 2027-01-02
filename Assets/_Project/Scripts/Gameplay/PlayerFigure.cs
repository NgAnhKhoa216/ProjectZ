using ProjectZ.Core;
using ProjectZ.Core.Lan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Shows what a player does: walking, aiming, swinging, climbing, and the weapon in hand.</summary>
    [RequireComponent(typeof(Figure))]
    public sealed class PlayerFigure : MonoBehaviour
    {
        private const float KickSeconds = 0.12f;
        private const float LensDistance = 0.22f;
        private const float FlashSeconds = 0.05f;
        private const float LandSeconds = 0.22f;
        private const float CollapseSeconds = 1f;
        private const float RefuelSeconds = 1.8f;

        /// <summary>When a pump or bolt moves: seconds after the shot, and the part of the time to the next one.</summary>
        private const float CycleStart = 0.3f;
        private const float CycleEnd = 0.85f;
        private const float DieSeconds = 0.6f;

        // Lying on the back, the body would sink half into the ground.
        private const float BodyThickness = 0.13f;

        /// <summary>Longer than this in the Z direction is held with both hands apart.</summary>
        private const float LongGun = 0.45f;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private MeshFilter weapon;
        [SerializeField] private MeshFilter ammo;
        [SerializeField] private Transform torch;
        [SerializeField] private GameObject flash;
        [SerializeField] private Material[] outfits;

        [Tooltip("The three bags from small to large, the vest and the helmet.")]
        [SerializeField] private Renderer[] gear = new Renderer[0];
        [SerializeField, Min(0.01f)] private float swingSeconds = 0.26f;
        [SerializeField, Min(0.01f)] private float stabSeconds = 0.5f;

        [Tooltip("A gun stays up this long after a shot. Then it is lowered while moving.")]
        [SerializeField, Min(0f)] private float aimSeconds = 1.2f;

        [Tooltip("The weapon is out of sight this long while it is changed.")]
        [SerializeField, Min(0f)] private float drawSeconds = 0.18f;

        [SerializeField] private Vector3 handOffset = new Vector3(0f, -0.27f, 0.02f);

        private Figure figure;
        private WeaponConfig shownWeapon;
        private float drawLeft;
        private float swingLeft;
        private float kick;
        private float aimLeft;
        private float flashLeft;
        private float landLeft;
        private float reloadTime;
        private float shotAge = 100f;
        private float refuelLeft;
        private int fuel = int.MaxValue;
        private bool wasAirborne;
        private bool wasInCar;
        private bool wasDown;
        private float collapse = 1f;
        private float deadFor;
        private float climbed;
        private float trapTime;
        private float useTime;
        private MeshFilter used;
        private MeleeMove move;

        /// <summary>The whole movement of a throw. The item leaves the hand in the middle of it.</summary>
        private const float ThrowLength = Throwing.ReleaseSeconds / 0.46f;
        private float throwLeft;
        private ItemConfig thrown;
        private const float ShoveLength = 0.42f;

        /// <summary>A bat is slower than a knife, and a strong attack is as long as its wind-up needs.</summary>
        private float SwingLength => move >= MeleeMove.Shove ? ShoveLength : move == MeleeMove.Strong ? shownWeapon.StrongSeconds / BodyMotion.StrongWindup
            : move == MeleeMove.Stab ? stabSeconds
            : shownWeapon.MeleeStyle == MeleeStyle.Bat ? swingSeconds * 1.6f
            : shownWeapon.MeleeStyle == MeleeStyle.Blade ? swingSeconds * 1.25f : swingSeconds;
        /// <summary>Also a chainsaw, which is held the same way.</summary>
        private bool IsLongGun => shownWeapon.IsMotor || shownWeapon.Kind == WeaponKind.Gun && shownWeapon.Model != null
            && shownWeapon.Model.bounds.size.z > LongGun;

        private bool IsRefueling => refuelLeft > 0f && swingLeft <= 0f;

        /// <summary>Progress of a reload, or of filling the tank, from 0 to 1.</summary>
        private float Reloaded => IsRefueling ? 1f - refuelLeft / RefuelSeconds : Mathf.Clamp01(reloadTime / shownWeapon.ReloadSeconds);

        /// <summary>The end of the barrel, in the world.</summary>
        public Vector3 Muzzle { get; private set; }

        private const float PourSeconds = 4f;

        [Tooltip("The can in the hands while a car is refuelled, with what runs out of it as its child.")]
        [SerializeField] private Transform fuelCan;
        [SerializeField] private Transform fuelStream;
        private float pourTime;

        private void Awake() => figure = GetComponent<Figure>();

        private void Start()
        {
            shownWeapon = character.Weapons.Current.Config;
            weapon.sharedMesh = shownWeapon.Model;
            character.Weapons.Swung += started =>
            {
                move = started;
                swingLeft = SwingLength;
                aimLeft = aimSeconds;
                if (shownWeapon.IsMotor) kick = 0.35f;
            };
            character.Thrown += (item, from, to) =>
            {
                thrown = item;
                throwLeft = ThrowLength;
                aimLeft = 0f;
            };
            character.Weapons.Fired += (from, to) =>
            {
                kick = 1f;
                shotAge = 0f;
                aimLeft = aimSeconds;
                flashLeft = FlashSeconds;
            };
        }

        /// <summary>Gives every player in co-op different clothes.</summary>
        /// <param name="number">Of the player.</param>
        /// <param name="role">Whoever has one wears its clothes.</param>
        public void Wear(int number, Role role)
        {
            const int plain = 4;
            figure.Skin.sharedMaterial = outfits[role != Role.None && plain + (int)role <= outfits.Length ? plain - 1 + (int)role : number % plain];
        }

        private void LateUpdate()
        {
            // The windows of a car are dark, and those of the helicopter as well.
            bool isRiding = character.Car != null && character.Car.IsOpen;
            bool isInCar = character.Car != null && !isRiding || character.Session.IsRescued;
            if (isInCar || wasInCar) figure.Skin.forceRenderingOff = isInCar;
            wasInCar = isInCar;
            ShowGear();
            if (ammo.gameObject.activeSelf) ammo.gameObject.SetActive(false);
            if (used != null && (isInCar || isRiding)) used.gameObject.SetActive(false);
            if (isInCar || isRiding) if (fuelCan != null) fuelCan.gameObject.SetActive(false);
            if (isInCar)
            {
                weapon.gameObject.SetActive(false);
                torch.gameObject.SetActive(false);
                flash.SetActive(false);
                return;
            }

            if (isRiding)
            {
                weapon.gameObject.SetActive(false);
                torch.gameObject.SetActive(false);
                flash.SetActive(false);
                transform.localScale = Vector3.one;
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                figure.Show(new BodyState { Arms = character.Car.Driver == character ? ArmPose.Ride : ArmPose.RideBehind, Time = Time.time }, Time.deltaTime);
                return;
            }

            swingLeft = Mathf.Max(0f, swingLeft - Time.deltaTime);
            climbed = character.IsClimbing ? climbed + Time.deltaTime / character.ClimbSeconds : 0f;
            kick = Mathf.Max(0f, kick - Time.deltaTime / KickSeconds);
            landLeft = wasAirborne && !character.IsAirborne ? LandSeconds : Mathf.Max(0f, landLeft - Time.deltaTime);
            wasAirborne = character.IsAirborne;
            drawLeft -= Time.deltaTime;
            throwLeft = Mathf.Max(0f, throwLeft - Time.deltaTime);
            aimLeft -= Time.deltaTime;
            reloadTime = character.IsReloading ? reloadTime + Time.deltaTime : 0f;
            shotAge += Time.deltaTime;
            refuelLeft -= Time.deltaTime;
            if (shownWeapon != character.Weapons.Current.Config)
            {
                shownWeapon = character.Weapons.Current.Config;
                weapon.sharedMesh = shownWeapon.Model;
                drawLeft = drawSeconds;
                shotAge = 100f;
                refuelLeft = 0f;
                fuel = int.MaxValue;
            }

            if (shownWeapon.IsMotor)
            {
                int now = character.Weapons.Current.Melee.HitsLeft;
                if (now > fuel) refuelLeft = RefuelSeconds;
                fuel = now;
            }

            // Crouching squeezes the whole character. The figure bends its knees instead.
            Transform parent = transform.parent;
            transform.localScale = new Vector3(1f, 1f / Mathf.Max(0.1f, parent.localScale.y), 1f);
            bool isDead = character.Health.IsDead;
            collapse = character.IsDown && !isDead ? Mathf.Max(0f, collapse - Time.deltaTime / CollapseSeconds) : 1f;
            deadFor = isDead ? deadFor + Time.deltaTime : 0f;
            if (character.IsDown && !wasDown) TopDownCamera.Shake(character.transform.position, 0.3f);
            wasDown = character.IsDown;
            // The character of a sleeper stays upright, because only its direction goes over the network.
            bool isSleeping = character.IsSleeping && !isDead;
            // At the start of a game the scene moves the body, while the character already stands where it ends.
            if (character.Scene.HasValue)
            {
                ScenePose scene = character.Scene.Value;
                transform.localPosition = new Vector3(0f, scene.Height, -scene.Back);
                transform.localRotation = Quaternion.Euler(scene.Pitch, 0f, 0f);
                figure.ShowExactly(scene.State);
                HoldWeapon();
                return;
            }

            staggered = character.Footing == Footing.Staggered ? staggered + Time.deltaTime : 0f;
            sinceBlow = character.Footing == Footing.Fallen && !isDead && !character.IsDown ? sinceBlow + Time.deltaTime : 0f;
            if (sinceBlow > 0f)
            {
                ShowFallen();
                return;
            }

            // The character lies at once. The body takes its time to tip over.
            float lying = Mathf.Clamp01(deadFor / DieSeconds);
            lying *= lying;
            transform.localPosition = isDead ? Vector3.forward * (BodyThickness * lying)
                : isSleeping ? Vector3.up * BodyThickness : Vector3.zero;
            transform.localRotation = isSleeping ? Quaternion.Euler(-90f, 0f, 0f)
                : isDead ? Quaternion.Slerp(Quaternion.identity, TownView.LieAt(character.transform.position, character.transform.eulerAngles.y), lying) * Quaternion.Euler(90f * (1f - lying), 0f, 0f) : Quaternion.identity;

            figure.Show(new BodyState
            {
                Arms = PickArms(),
                Swing = throwLeft > 0f ? 1f - throwLeft / ThrowLength : swingLeft > 0f ? 1f - swingLeft / SwingLength : 0f,
                Style = shownWeapon.Kind == WeaponKind.Melee && shownWeapon.Model == null ? MeleeStyle.Fist : shownWeapon.MeleeStyle,
                Move = move,
                HasTorch = character.IsLightOn && !IsLongGun,
                Kick = kick,
                Reload = staggered > 0f ? Mathf.Clamp01(staggered / StaggerLength) : character.IsTreating && !character.IsDown ? Used : character.Work == PlayerWork.Freeing ? Freed : character.Work == PlayerWork.Refueling ? Poured : Reloaded,
                Cycle = Mathf.InverseLerp(CycleStart, shownWeapon.SecondsBetweenShots * CycleEnd, shotAge) % 1f,
                ReloadStyle = shownWeapon.ReloadStyle,
                IsCrouching = character.IsCrouching || character.IsKneeling,
                IsDown = character.IsDown,
                Collapse = collapse,
                IsSleeping = isSleeping,
                HurtsHead = character.Hurts(BodyPart.Head),
                HurtsChest = character.Hurts(BodyPart.Chest),
                HurtsBelly = character.Hurts(BodyPart.Stomach),
                HurtsArmLeft = character.Hurts(BodyPart.LeftArm),
                HurtsArmRight = character.Hurts(BodyPart.RightArm),
                Climb = character.IsGoingDown ? 1f - climbed : climbed,
                ClimbRise = character.ClimbRise,
                LimpLeft = character.LimpLeft,
                LimpRight = character.LimpRight,
                IsAirborne = character.IsAirborne && !character.IsClimbing,
                Landing = landLeft / LandSeconds,
                IsDead = isDead,
                Time = Time.time
            }, Time.deltaTime);
            HoldWeapon();
        }

        private float sinceBlow;
        private float staggered;
        private const float StaggerLength = 0.9f;

        /// <summary>Over on the back, a moment on the ground, and slowly up again.</summary>
        private void ShowFallen()
        {
            if (sinceBlow <= Time.deltaTime) TopDownCamera.Shake(character.transform.position, 0.3f);
            (float fall, float rise) = character.FallShareAt(sinceBlow);
            (float pitch, float height, float back) = GettingUp.Root(true, rise);
            Quaternion lean = Quaternion.Slerp(Quaternion.identity, TownView.LieAt(character.transform.position, character.transform.eulerAngles.y), fall * (1f - rise));
            transform.localPosition = lean * new Vector3(0f, height * fall, -back * fall);
            transform.localRotation = lean * Quaternion.Euler(pitch * fall, 0f, 0f);
            figure.ShowExactly(new BodyState { Arms = fall < 1f ? ArmPose.Tumble : ArmPose.Spread, Rise = rise, Time = Time.time });
            HoldWeapon();
        }

        private void ShowGear()
        {
            for (int i = 0; i < gear.Length; i++)
            {
                gear[i].enabled = i < 3 ? character.BagLevel == i + 1 : (character.Worn & (i == 3 ? Gear.Vest : Gear.Helmet)) != 0;
                // In a car, or below a floor that is hidden.
                gear[i].forceRenderingOff = figure.Skin.forceRenderingOff;
            }
        }

        private ArmPose PickArms()
        {
            if (character.IsDown) return character.IsTreating ? ArmPose.Treat : collapse > 0.15f ? ArmPose.Relaxed : ArmPose.PistolDown;
            if (character.IsVaulting) return ArmPose.Vault;
            if (character.IsOnLadder) return ArmPose.Ladder;
            if (character.IsClimbing) return ArmPose.Climb;
            if (staggered > 0f) return ArmPose.Stumble;
            if (character.IsGuarding || swingLeft > 0f && move >= MeleeMove.Shove) return ArmPose.Guard;
            if (character.IsTreating) return PoseFor(character.UsedItem);
            if (throwLeft > 0f) return ArmPose.Throw;
            if (character.Work == PlayerWork.Refueling) return ArmPose.Pour;
            if (character.Work == PlayerWork.Repairing) return ArmPose.Hammer;
            if (character.Work == PlayerWork.Freeing) return ArmPose.Free;
            if (character.IsSearching) return character.IsKneeling ? ArmPose.SearchLow : ArmPose.Search;
            if (drawLeft > 0f) return ArmPose.Relaxed;

            float speed = Mathf.Abs(figure.Speed);
            bool isSprinting = speed > character.WalkSpeed * 1.2f;
            bool isMoving = speed > 0.4f;
            if (shownWeapon.Kind == WeaponKind.Melee && !shownWeapon.IsMotor)
            {
                if (swingLeft > 0f) return move == MeleeMove.Stab ? ArmPose.Stab : ArmPose.Swing;
                return character.IsCrouching ? ArmPose.BladeSneak
                    : isSprinting ? ArmPose.BladeRun
                    : aimLeft > 0f ? ArmPose.BladeGuard
                    : ArmPose.BladeRest;
            }

            if (IsRefueling) return ArmPose.Refuel;
            if (character.IsReloading) return IsLongGun ? ArmPose.LongReload : ArmPose.PistolReload;
            bool isAiming = character.IsAiming || aimLeft > 0f;
            if (character.IsCrouching && !isAiming) return IsLongGun ? ArmPose.LongCrouch : ArmPose.PistolCrouch;
            if (IsLongGun) return isAiming ? ArmPose.LongAim : isMoving ? ArmPose.LongLow : ArmPose.LongRest;
            return isAiming ? ArmPose.PistolAim : isSprinting ? ArmPose.PistolRun
                : isMoving ? ArmPose.PistolLow : ArmPose.PistolRest;
        }

        /// <summary>From 0 to 1. For a teammate it is only known that it goes on, so it is counted here.</summary>
        private float Poured => character.SearchProgress > 0f ? character.SearchProgress : Mathf.Clamp(pourTime / PourSeconds, 0f, 0.8f);

        private float Used => character.SearchProgress > 0f ? character.SearchProgress
            : character.UsedItem == null ? 0f : Mathf.Clamp(useTime / character.SecondsFor(character.UsedItem), 0f, 0.99f);

        private ArmPose PoseFor(ItemConfig item)
        {
            if (item == null) return ArmPose.Treat;
            // First something out of the box on the ground, and then around the arm.
            if (character.IsKneeling) return Used < 0.4f ? ArmPose.SearchLow : ArmPose.Treat;
            if (!item.IsConsumed) return item.Treats == Treatment.Disinfect ? ArmPose.Disinfect : ArmPose.Treat;
            return item.HungerRestored > 0f ? ArmPose.Eat : item.ThirstRestored > 0f ? ArmPose.Drink : ArmPose.Swallow;
        }

        /// <summary>What is eaten, drunk or applied, in the hand that holds it. A kit stands on the ground.</summary>
        private void ShowUsed()
        {
            const float aheadOfKnees = 0.62f, inHand = 0.04f;
            useTime = character.IsTreating ? useTime + Time.deltaTime : 0f;
            ItemConfig item = character.IsTreating ? character.UsedItem : null;
            // Not before the hand has it, and gone when it is put away.
            bool isShown = item != null && item.Model != null && !character.Health.IsDead && Used > 0.07f && Used < 0.94f;
            if (used == null)
            {
                if (!isShown) return;
                used = new GameObject("Used").AddComponent<MeshFilter>();
                used.transform.SetParent(ammo.transform.parent, false);
                Material look = character.Drops == null ? null : character.Drops.ThingMaterial;
                used.gameObject.AddComponent<MeshRenderer>().sharedMaterial = look != null ? look : ammo.GetComponent<MeshRenderer>().sharedMaterial;
            }

            used.gameObject.SetActive(isShown);
            if (!isShown) return;
            used.sharedMesh = item.Model;
            Quaternion facing = character.transform.rotation;
            Bounds size = item.Model.bounds;
            if (character.IsKneeling)
            {
                Vector3 ground = character.transform.position + facing * Vector3.forward * aheadOfKnees;
                used.transform.SetPositionAndRotation(ground - Vector3.up * size.min.y, facing);
                return;
            }

            ArmPose pose = PoseFor(item);
            bool isTipped = pose == ArmPose.Drink || pose == ArmPose.Swallow || pose == ArmPose.Disinfect;
            Transform hand = pose == ArmPose.Eat ? figure.LeftHand : figure.RightHand;
            Quaternion turn = isTipped ? facing * figure.WeaponTurn : facing;
            used.transform.SetPositionAndRotation(hand.TransformPoint(handOffset) + facing * Vector3.forward * inHand - turn * size.center, turn);
        }

        /// <summary>The same for a leg in a trap.</summary>
        private float Freed => character.SearchProgress > 0f ? character.SearchProgress : Mathf.Clamp(trapTime / PlayerCharacter.TrapSeconds, 0f, 0.99f);

        private void Pour()
        {
            bool isPouring = character.Work == PlayerWork.Refueling;
            trapTime = character.Work == PlayerWork.Freeing ? trapTime + Time.deltaTime : 0f;
            pourTime = isPouring ? pourTime + Time.deltaTime : 0f;
            if (fuelCan == null) return;
            fuelCan.gameObject.SetActive(isPouring);
            if (!isPouring) return;
            const float flows = 0.8f;
            float share = BodyMotion.PourShare(Poured);
            fuelCan.SetPositionAndRotation(figure.RightHand.TransformPoint(handOffset), character.transform.rotation * figure.WeaponTurn);
            // Only while the spout points down. It trembles a little.
            bool isFlowing = share > flows;
            fuelStream.gameObject.SetActive(isFlowing);
            if (!isFlowing) return;
            fuelStream.rotation = character.transform.rotation;
            float thick = 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 12f, 0f);
            fuelStream.localScale = new Vector3(thick, 1f, thick);
        }

        private void HoldWeapon()
        {
            bool isBusy = character.IsClimbing || character.IsSearching || character.IsSleeping || character.Health.IsDead || character.Scene.HasValue;
            // The weapon waits until the hand is free again.
            bool isVisible = drawLeft <= 0f && !isBusy && throwLeft <= 0f;
            if (throwLeft > ThrowLength - Throwing.ReleaseSeconds && thrown.Model != null)
            {
                ammo.sharedMesh = thrown.Model;
                ammo.transform.SetPositionAndRotation(figure.RightHand.TransformPoint(handOffset), character.transform.rotation);
                ammo.gameObject.SetActive(true);
            }

            weapon.gameObject.SetActive(isVisible);
            Pour();
            ShowUsed();
            // A long gun has its light on the barrel, also while it is off.
            torch.gameObject.SetActive(isVisible && (character.IsLightOn || IsLongGun));
            // Shown before it is counted down, so that a slow computer shows it too.
            flash.SetActive(isVisible && flashLeft > 0f);
            flashLeft -= Time.deltaTime;
            Quaternion facing = character.transform.rotation;
            if (!isVisible)
            {
                character.PlaceLight(character.ShotOrigin + facing * Vector3.forward * LensDistance);
                return;
            }

            Quaternion turn = facing * figure.WeaponTurn;
            weapon.transform.SetPositionAndRotation(figure.RightHand.TransformPoint(handOffset), turn);
            if (shownWeapon.AmmoModel != null && (IsRefueling || character.IsReloading && BodyMotion.HoldsAmmo(shownWeapon.ReloadStyle, Reloaded)))
            {
                ammo.sharedMesh = shownWeapon.AmmoModel;
                // A can tips over, up to its spout.
                float tip = IsRefueling ? Mathf.Clamp01(Mathf.Min(Reloaded - 0.15f, 0.85f - Reloaded) * 8f) * 60f : 0f;
                ammo.transform.SetPositionAndRotation(figure.LeftHand.TransformPoint(handOffset), turn * Quaternion.Euler(tip, 0f, 0f));
                ammo.gameObject.SetActive(true);
            }

            if (shownWeapon.Model != null)
            {
                Bounds gun = shownWeapon.Model.bounds;
                Muzzle = weapon.transform.position + turn * new Vector3(0f, gun.max.y - 0.02f, gun.max.z);
            }

            if (flash.activeSelf)
            {
                // A new angle for every shot, or fast weapons would seem to have a lamp in front.
                flash.transform.SetPositionAndRotation(Muzzle, turn * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            }

            if (IsLongGun)
            {
                torch.SetPositionAndRotation(
                    weapon.transform.position + turn * new Vector3(0f, -0.03f, BodyMotion.ForeGrip + 0.06f), turn);
            }
            else
            {
                torch.SetPositionAndRotation(figure.LeftHand.TransformPoint(handOffset), facing);
            }

            // In front of the hands, or they would throw a shadow into the beam.
            character.PlaceLight(torch.position + torch.forward * LensDistance);
        }
    }
}
