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

        public PauseMenu(GameSession session)
        {
            this.session = session;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0f;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);

            VisualElement panel = UiStyle.CreatePanel(22f);
            panel.style.width = 300f;
            panel.Add(UiStyle.CreateText("Paused", 28));
            panel.Add(hint = UiStyle.CreateText("", 14));
            hint.style.color = UiStyle.Warning;
            panel.Add(UiStyle.CreateButton("Continue", () => session.SetPaused(false), true));
            panel.Add(restart = UiStyle.CreateButton("Restart", () =>
            {
                session.SetPaused(false);
                session.Restart();
            }));
            panel.Add(UiStyle.CreateButton("Main Menu", () =>
            {
                session.SetPaused(false);
                session.ReturnToMenu();
            }));
            panel.Add(UiStyle.CreateButton("Exit Game", Application.Quit));
            Add(panel);
        }

        public void Refresh()
        {
            UiStyle.Show(this, session.IsPaused);
            if (!session.IsPaused) return;
            hint.text = session.IsSolo ? "" : session.IsReplica
                ? "The game goes on while this is open."
                : "The game goes on while this is open. If you leave, it ends for everyone.";
            // Only the host can restart.
            UiStyle.Show(restart, !session.IsReplica);
        }
    }
}
