using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>Continue, restart or leave. Alone it stops the game, and in co-op the game goes on.</summary>
    internal sealed class PauseMenu : VisualElement
    {
        private readonly GameSession session;
        private readonly Label hint;
        private readonly Button restart;
        private readonly VisualElement main = new VisualElement();
        private readonly VisualElement settings;

        public PauseMenu(GameSession session)
        {
            this.session = session;
            UiStyle.Fill(this);
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            style.backgroundColor = UiStyle.Cover;

            VisualElement panel = UiStyle.CreatePanel(22f);
            panel.style.width = 340f;
            panel.Add(UiStyle.CreateTitle("Paused", out _));
            panel.Add(main);
            panel.Add(settings = new SettingsPage(() => ShowSettings(false)));
            main.Add(hint = UiStyle.CreateText("", 14, TextAnchor.MiddleLeft));
            hint.style.color = UiStyle.Warning;
            main.Add(UiStyle.CreateButton("Continue", () => session.SetPaused(false), true));
            main.Add(UiStyle.CreateButton("Settings", () => ShowSettings(true)));
            main.Add(restart = UiStyle.CreateButton("Restart", () =>
            {
                session.SetPaused(false);
                session.Restart();
            }));
            main.Add(UiStyle.CreateButton("Main Menu", () =>
            {
                session.SetPaused(false);
                session.ReturnToMenu();
            }));
            main.Add(UiStyle.CreateButton("Exit Game", UiStyle.ExitGame));
            Add(panel);
            ShowSettings(false);
        }

        private void ShowSettings(bool isOpen)
        {
            UiStyle.Show(settings, isOpen);
            UiStyle.Show(main, !isOpen);
        }

        public void Refresh()
        {
            UiStyle.Show(this, session.IsPaused);
            if (!session.IsPaused)
            {
                ShowSettings(false);
                return;
            }

            hint.text = session.IsSolo ? GameSaver.Status : session.IsReplica
                ? "The game goes on while this is open."
                : $"{GameSaver.Status} The game goes on while this is open. If you leave, it ends for everyone.";
            // Only the host can restart.
            UiStyle.Show(restart, !session.IsReplica);
        }
    }
}
