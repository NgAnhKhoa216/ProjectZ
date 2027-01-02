using System;
using UnityEngine.SceneManagement;

namespace ProjectZ.Gameplay
{
    /// <summary>The way into a game. The interface covers the screen first, because nothing moves while the town is built.</summary>
    public static class SceneGate
    {
        /// <summary>Shows a cover and then calls back. Null without an interface.</summary>
        public static Action<Action> Cover { get; set; }

        /// <param name="scene">Name of it.</param>
        /// <param name="isWanted">Asked right before it loads. Null for always.</param>
        public static void Load(string scene, Func<bool> isWanted = null)
        {
            if (Cover == null) Go();
            else Cover(Go);

            void Go()
            {
                if (isWanted == null || isWanted()) SceneManager.LoadScene(scene);
            }
        }
    }
}
