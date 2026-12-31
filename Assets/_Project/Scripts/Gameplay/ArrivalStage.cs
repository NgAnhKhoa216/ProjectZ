using ProjectZ.Core;
using ProjectZ.TownPlan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Plays the scene in which the character at this computer gets up after the opening film: the crawl out of
    /// the plane, the bird at the beach, and the explosion of the bunker. Nothing of it changes the game.
    /// </summary>
    public sealed class ArrivalStage : MonoBehaviour
    {
        private const float ViewShare = 0.4f, ViewSeconds = 2.5f;

        [SerializeField] private PlayerCharacter player;
        [SerializeField] private Mesh birdBody;
        [SerializeField] private Mesh birdWing;
        [SerializeField] private Material birdMaterial;
        [SerializeField] private AudioClip gull;
        [SerializeField] private AudioClip ringing;
        [SerializeField] private AudioClip drag;

        private AudioSource source;
        private Transform bird;
        private Transform leftWing;
        private Transform rightWing;
        private Vector3 origin;
        private float metres;
        private float lastTime;
        private bool hasBegun;

        /// <summary>The one of the open scene, or null.</summary>
        public static ArrivalStage Current { get; private set; }

        /// <summary>The direction away from the wreck.</summary>
        public Vector3 Way { get; private set; } = Vector3.forward;

        /// <summary>A part of the normal view, close to the character during the scene.</summary>
        public float View { get; private set; } = 1f;

        private void Awake()
        {
            Current = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        /// <summary>Puts the character where the scene begins. Call when the film begins as well, because nobody sees it then.</summary>
        public void Prepare(ArrivalKind kind)
        {
            Arrival arrival = default;
            foreach (Arrival one in TownView.Layout.Arrivals) if (one.Kind == kind) arrival = one;
            Vector3 place = player.transform.position;
            origin = new Vector3(arrival.Origin.X, place.y, arrival.Origin.Z);
            Vector3 way = place - origin;
            way.y = 0f;
            Way = way == Vector3.zero ? Vector3.forward : way.normalized;
            metres = Mathf.Min(ArrivalScene.Length(kind), way.magnitude);
            hasBegun = false;
            lastTime = 0f;
            View = ViewShare;
        }

        /// <summary>Shows a moment of the scene.</summary>
        /// <param name="kind">Which one.</param>
        /// <param name="time">Seconds since it began.</param>
        public void Show(ArrivalKind kind, float time)
        {
            if (!hasBegun) Begin(kind);
            hasBegun = true;
            player.Scene = ArrivalScene.At(kind, time, metres);
            View = Mathf.Lerp(ViewShare, 1f, Mathf.SmoothStep(0f, 1f, (time - ArrivalScene.Seconds + ViewSeconds) / ViewSeconds));
            if (kind == ArrivalKind.Shipwreck) MoveBird(time);
            if (kind == ArrivalKind.Bunker && Passes(ArrivalScene.BlastAt)) BlowUp();
            if (kind == ArrivalKind.PlaneCrash) for (int i = 0; i < 5; i++) if (Passes(1.1f + i * 1.32f)) Play(drag, 0.7f);
            lastTime = time;

            bool Passes(float at) => lastTime < at && time >= at;
        }

        /// <summary>The character is on its feet, and the game begins.</summary>
        public void End()
        {
            player.Scene = null;
            View = 1f;
            if (bird != null) Destroy(bird.gameObject);
        }

        private void Begin(ArrivalKind kind)
        {
            if (kind != ArrivalKind.Shipwreck) return;
            bird = CreatePart("Gull", transform, birdBody);
            leftWing = CreatePart("Wing", bird, birdWing);
            rightWing = CreatePart("Wing", bird, birdWing);
            leftWing.localScale = new Vector3(-1f, 1f, 1f);
            leftWing.localPosition = rightWing.localPosition = Vector3.up * 0.19f;
        }

        private Transform CreatePart(string title, Transform parent, Mesh mesh)
        {
            var part = new GameObject(title);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = birdMaterial;
            return part.transform;
        }

        /// <summary>Comes down in a curve, sits on the head and pecks, and is gone when the head moves.</summary>
        private void MoveBird(float time)
        {
            if (bird == null) return;
            Quaternion facing = Quaternion.LookRotation(Way);
            // On the back the head is behind the feet.
            Vector3 head = player.transform.position - Way * (1.62f + GettingUp.BackOnBack) + Vector3.up * 0.3f;
            const float arrives = ArrivalScene.PerchAt, leaves = ArrivalScene.ScareAt;
            float coming = Mathf.Clamp01((arrives - time) / 2f), going = Mathf.Clamp01((time - leaves) / 2.6f);
            float away = Mathf.Max(coming, going);
            Vector3 side = facing * (going > 0f ? new Vector3(-1f, 0f, -0.4f) : new Vector3(1f, 0f, 0.5f));
            bird.position = head + side * (9f * away) + Vector3.up * (5f * away * away + (away > 0f ? 0.12f : 0f));
            bool isFlying = away > 0f;
            Vector3 look = going > 0f ? side : isFlying ? -side : facing * new Vector3(0.6f, 0f, 1f);
            float peck = isFlying ? 0f : Mathf.Max(0f, Mathf.Sin((time - arrives) * 5.2f)) * 38f;
            bird.rotation = Quaternion.LookRotation(look) * Quaternion.Euler(peck, 0f, 0f);
            float beat = isFlying ? Mathf.Sin(time * 26f) * 48f : 0f;
            leftWing.localRotation = Quaternion.Euler(0f, isFlying ? 0f : -74f, -beat);
            rightWing.localRotation = Quaternion.Euler(0f, isFlying ? 0f : 74f, beat);
            if (lastTime < arrives - 1f && time >= arrives - 1f || lastTime < leaves && time >= leaves) Play(gull, 0.8f);
            bird.gameObject.SetActive(going < 1f);
        }

        private void BlowUp()
        {
            if (Hazards.Current != null) Hazards.Current.StageBlast(origin);
            Play(ringing, 0.8f);
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null) source.PlayOneShot(clip, volume * GameSettings.Effects);
        }
    }
}
