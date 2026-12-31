using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.Video;

namespace ProjectZ.UI
{
    /// <summary>Plays the film of how somebody came here. The rest of the game is silent meanwhile.</summary>
    internal sealed class ArrivalFilm
    {
        private readonly VideoPlayer player;
        private bool hasFailed;

        /// <param name="owner">Gets the player.</param>
        /// <param name="clip">Must not be null.</param>
        public ArrivalFilm(GameObject owner, VideoClip clip)
        {
            Picture = new RenderTexture((int)clip.width, (int)clip.height, 0);
            player = owner.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = Picture;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
            player.errorReceived += (_, message) =>
            {
                Debug.LogWarning($"The opening film cannot be played, so there is only a picture. {message}");
                hasFailed = true;
            };
            player.Play();
        }

        public RenderTexture Picture { get; }

        /// <summary>Whether there is a picture. Not in the first moment, and never when this computer cannot play it.</summary>
        public bool IsShown => !hasFailed && player != null && player.isPrepared && player.frame >= 0;

        /// <param name="loudness">From 0 to 1.</param>
        public void SetVolume(float loudness)
        {
            if (player == null) return;
            if (player.isPrepared && player.audioTrackCount > 0) player.SetDirectAudioVolume(0, loudness * GameSettings.Effects);
            // The sound of the film does not go through the listener.
            AudioListener.volume = hasFailed ? 1f : 1f - loudness;
        }

        public void Stop()
        {
            AudioListener.volume = 1f;
            if (player == null) return;
            player.Stop();
            Object.Destroy(player);
            Picture.Release();
        }
    }
}
