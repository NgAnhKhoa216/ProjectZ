using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>Variations of one sound. One is picked at random, at a slightly random pitch.</summary>
    [Serializable]
    public sealed class SoundSet
    {
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 1f;

        [Tooltip("Metres at which it can no longer be heard.")]
        [Min(1f)] public float range = 25f;

        [Range(0f, 0.5f)] public float pitchVariation = 0.08f;

        public SoundSet()
        {
        }

        public SoundSet(float volume, float range)
        {
            this.volume = volume;
            this.range = range;
        }

        /// <summary>This set, or the other one when this has no clips.</summary>
        public SoundSet Or(SoundSet other) => clips.Length > 0 ? this : other;

        /// <summary>Null when the set is empty.</summary>
        public AudioClip Pick() => clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
    }

    /// <summary>Every sound except the attack sounds, which belong to their weapon.</summary>
    [CreateAssetMenu(menuName = "Project Z/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        [Header("Attacks")]
        public SoundSet weapon = new SoundSet(0.9f, 60f);
        public SoundSet zombieHit = new SoundSet(0.7f, 25f);
        public SoundSet reload = new SoundSet(0.7f, 12f);

        [Header("What the surroundings do to a shot")]
        public SoundSet tailRoom = new SoundSet(0.8f, 60f);
        public SoundSet tailHall = new SoundSet(0.85f, 70f);
        public SoundSet tailStreet = new SoundSet(0.65f, 80f);
        public SoundSet tailField = new SoundSet(0.5f, 90f);

        [Tooltip("Rolls back from far away after a powerful gun, only outside.")]
        public SoundSet tailFar = new SoundSet(0.9f, 160f);

        [Tooltip("Loops of a chainsaw.")]
        public AudioClip chainsawIdle;
        public AudioClip chainsawRun;

        [Tooltip("A building with more square metres sounds like a hall.")]
        [Min(1f)] public float hallArea = 200f;

        [Header("Player")]
        public SoundSet footstep = new SoundSet(0.45f, 16f);
        public SoundSet playerHurt = new SoundSet(0.8f, 25f);
        public SoundSet playerDeath = new SoundSet(0.9f, 40f);
        public SoundSet pickup = new SoundSet(0.6f, 10f);
        public SoundSet search = new SoundSet(0.5f, 10f);
        public SoundSet use = new SoundSet(0.6f, 10f);
        public SoundSet levelUp = new SoundSet(0.6f, 10f);
        public SoundSet heartbeat = new SoundSet(0.8f, 10f) { pitchVariation = 0f };

        [Header("Zombies")]
        public SoundSet zombieGroan = new SoundSet(0.55f, 24f);
        public SoundSet zombieAttack = new SoundSet(0.8f, 25f);
        public SoundSet zombieDeath = new SoundSet(0.7f, 30f);
        public SoundSet zombieScream = new SoundSet(1f, 70f);
        public SoundSet zombieBurst = new SoundSet(1f, 60f);

        [Header("Building")]
        public SoundSet structureWork = new SoundSet(0.8f, 20f);
        public SoundSet structureHit = new SoundSet(0.8f, 30f);
        public SoundSet structureBreak = new SoundSet(1f, 40f);

        public SoundSet doorOpen = new SoundSet(0.7f, 18f);
        public SoundSet doorClose = new SoundSet(0.8f, 22f);

        public SoundSet glass = new SoundSet(0.95f, 38f);
        public SoundSet vault = new SoundSet(0.7f, 14f);
        public SoundSet chop = new SoundSet(0.95f, 34f);
        public SoundSet treeFall = new SoundSet(1f, 60f);

        [Header("Thrown")]
        public SoundSet throwing = new SoundSet(0.6f, 16f);
        public SoundSet explosion = new SoundSet(1f, 150f);
        public SoundSet bottle = new SoundSet(1f, 45f);
        public SoundSet gas = new SoundSet(0.9f, 32f);
        public SoundSet grenadeLands = new SoundSet(0.7f, 24f);

        [Header("Weather and illness")]
        public SoundSet thunder = new SoundSet(1f, 200f);
        public SoundSet cough = new SoundSet(0.75f, 22f);

        [Header("Story")]
        public SoundSet radio = new SoundSet(0.8f, 60f) { pitchVariation = 0f };

        [Header("Cars")]
        public SoundSet crash = new SoundSet(1f, 60f);
        public SoundSet crashWood = new SoundSet(1f, 55f);
        public SoundSet crashStone = new SoundSet(1f, 55f);
        public SoundSet knockBin = new SoundSet(0.9f, 45f);
        public SoundSet knockPole = new SoundSet(0.95f, 55f);

        [Tooltip("A can that is emptied into a tank.")]
        public SoundSet pour = new SoundSet(0.8f, 16f) { pitchVariation = 0.02f };

        [Header("Loops")]
        public AudioClip rain;
        public AudioClip wind;
        public AudioClip fire;
        public AudioClip engine;
        public AudioClip helicopter;
        public AudioClip musicCalm;
        public AudioClip musicDanger;
        public AudioClip ambienceDay;
        public AudioClip ambienceNight;
        [Range(0f, 1f)] public float musicVolume = 0.35f;
        [Range(0f, 1f)] public float ambienceVolume = 0.45f;
        [Range(0f, 1f)] public float rainVolume = 0.6f;
        [Range(0f, 1f)] public float fireVolume = 0.5f;
        [Range(0f, 1f)] public float engineVolume = 0.55f;
        [Range(0f, 1f)] public float helicopterVolume = 0.9f;

        [Tooltip("Of the rain, heard in a building.")]
        [Range(0f, 1f)] public float indoorRain = 0.4f;

        [Tooltip("This many chasing zombies nearby bring the danger music to full volume.")]
        [Min(1)] public int zombiesForFullDanger = 4;
        [Min(1f)] public float dangerRange = 22f;
        [Min(0.1f)] public float musicFadeSeconds = 2.5f;

        [Header("Timing")]
        [Min(0.1f)] public float metresPerStep = 1.7f;
        [Min(0.1f)] public float minSecondsBetweenGroans = 1.2f;
        [Min(0.1f)] public float maxSecondsBetweenGroans = 4f;
    }
}
