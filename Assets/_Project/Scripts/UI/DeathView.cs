using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>
    /// The end of a character, one thing after the other: the picture closes around the body, what killed them, what they
    /// left behind, and only then what to do next.
    /// </summary>
    internal sealed class DeathView : VisualElement
    {
        private const float BarHeight = 92f, DarkSeconds = 2.2f, TitleAt = 1.1f, CauseAt = 2.3f, CountAt = 3.1f, BetweenCounts = 0.35f, CountSeconds = 0.7f, AdviceAt = 4.9f, ButtonsAt = 5.4f;

        private readonly GameSession session;
        private readonly PlayerCharacter player;
        private readonly VisualElement flash = new VisualElement();
        private readonly VisualElement shadow = new VisualElement();
        private readonly VisualElement upperBar = new VisualElement(), lowerBar = new VisualElement();
        private readonly Label title = UiStyle.CreateHead("YOU DIED", 104, TextAnchor.MiddleCenter);
        private readonly VisualElement line = new VisualElement();
        private readonly Label cause = UiStyle.CreateText("", 21);
        private readonly VisualElement counts = UiStyle.CreateLine();
        private readonly List<(VisualElement Box, Label Number, Func<float, string> Text)> numbers = new List<(VisualElement, Label, Func<float, string>)>();
        private readonly Label advice = UiStyle.CreateText("", 15);
        private readonly VisualElement buttons = UiStyle.CreateLine();
        private readonly Button again;
        private readonly Label waiting = UiStyle.CreateText("", 15);
        private Texture2D edge;
        private float age;
        private bool hasBegun;

        public DeathView(GameSession session, PlayerCharacter player)
        {
            this.session = session;
            this.player = player;
            UiStyle.Fill(this);
            UiStyle.Fill(shadow);
            shadow.style.backgroundImage = edge = CreateEdge();
            Add(shadow);
            UiStyle.Fill(flash);
            flash.style.backgroundColor = new Color(0.55f, 0.02f, 0.01f);
            Add(flash);
            foreach (VisualElement bar in new[] { upperBar, lowerBar })
            {
                bar.style.position = Position.Absolute;
                bar.style.left = bar.style.right = 0f;
                bar.style.backgroundColor = Color.black;
                Add(bar);
            }

            upperBar.style.top = lowerBar.style.bottom = 0f;
            var column = new VisualElement();
            UiStyle.Fill(column);
            column.style.alignItems = Align.Center;
            column.style.paddingTop = BarHeight + 26f;
            column.style.paddingBottom = BarHeight + 20f;
            Add(column);
            title.style.color = new Color(0.78f, 0.1f, 0.06f);
            column.Add(title);
            line.style.height = 2f;
            line.style.backgroundColor = new Color(0.78f, 0.1f, 0.06f);
            column.Add(line);
            cause.style.marginTop = 10f;
            column.Add(cause);

            // The body lies in the middle, and stays free.
            var gap = new VisualElement();
            gap.style.flexGrow = 1f;
            column.Add(gap);
            column.Add(counts);
            advice.style.marginTop = 14f;
            advice.style.maxWidth = 640f;
            advice.style.color = UiStyle.Faint;
            column.Add(advice);
            buttons.style.marginTop = 16f;
            buttons.Add(again = UiStyle.CreateButton("Try again   (Enter)", session.Restart, true));
            buttons.Add(UiStyle.CreateButton("Menu   (Esc)", session.ReturnToMenu));
            foreach (VisualElement button in buttons.Children()) button.style.width = 190f;
            again.style.marginRight = 12f;
            column.Add(buttons);
            waiting.style.marginTop = 12f;
            column.Add(waiting);
            UiStyle.Show(this, false);
        }

        /// <summary>It belongs to no file, so nothing else would free it.</summary>
        public void Dispose() => UnityEngine.Object.Destroy(edge);

        /// <summary>Call in every frame.</summary>
        public void Advance()
        {
            bool isShown = player.Health.IsDead && !session.IsRescued;
            UiStyle.Show(this, isShown);
            if (!isShown)
            {
                hasBegun = false;
                return;
            }

            if (!hasBegun) Begin();
            age += Time.unscaledDeltaTime;
            flash.style.opacity = 0.6f * Mathf.Clamp01(1f - age / 0.9f);
            shadow.style.opacity = Ease(age / DarkSeconds);
            upperBar.style.height = lowerBar.style.height = BarHeight * Ease(age / DarkSeconds);
            title.style.opacity = Ease((age - TitleAt) / 0.9f);
            // The letters drift apart while nobody looks.
            title.style.letterSpacing = Mathf.Lerp(2f, 16f, Ease((age - TitleAt) / 7f));
            line.style.width = 420f * Ease((age - TitleAt - 0.4f) / 0.8f);
            cause.style.opacity = Ease((age - CauseAt) / 0.6f);
            for (int i = 0; i < numbers.Count; i++)
            {
                float share = (age - CountAt - i * BetweenCounts) / CountSeconds;
                numbers[i].Box.style.opacity = Ease(share * 2f);
                numbers[i].Number.text = numbers[i].Text(Ease(share));
            }

            advice.style.opacity = Ease((age - AdviceAt) / 0.5f);
            // In co-op the others may still fight, and only the host begins again.
            UiStyle.Show(buttons, session.IsOver && age > ButtonsAt);
            UiStyle.Show(again, !session.IsReplica);
            waiting.text = !session.IsOver ? "Your team fights on" : session.IsReplica ? "Waiting for the host to start again" : "";
            waiting.style.opacity = Ease((age - AdviceAt) / 0.5f);
        }

        private static float Ease(float share) => Mathf.SmoothStep(0f, 1f, share);

        private void Begin()
        {
            hasBegun = true;
            age = 0f;
            (string what, string next) = FindCause();
            cause.text = what;
            advice.text = next;
            counts.Clear();
            numbers.Clear();
            float hours = (session.Clock.Day - 1) * 24f + session.Clock.Hour - session.DayConfig.StartHour;
            Count("SURVIVED", share => Duration(hours * share));
            Count("ZOMBIES KILLED", share => $"{Mathf.RoundToInt(session.Kills * share)}");
            Count("LEVEL", share => $"{Mathf.Max(1, Mathf.RoundToInt(player.Experience.Level * share))}");
            Count("DIFFICULTY", _ => session.Difficulty.ToString());
        }

        private static string Duration(float hours)
        {
            int all = Mathf.Max(0, Mathf.FloorToInt(hours));
            return all >= 24 ? $"{all / 24} d {all % 24} h" : $"{all} h {Mathf.FloorToInt((hours - all) * 60f):00} min";
        }

        private void Count(string name, Func<float, string> text)
        {
            var box = new VisualElement();
            box.style.minWidth = 150f;
            box.style.marginLeft = box.style.marginRight = 8f;
            box.style.alignItems = Align.Center;
            Label number = UiStyle.CreateHead("", 34, TextAnchor.MiddleCenter);
            box.Add(number);
            box.Add(UiStyle.CreateFaint(name, 12, TextAnchor.MiddleCenter));
            counts.Add(box);
            numbers.Add((box, number, text));
        }

        /// <summary>The host does not tell what it was, so it is guessed from what the character suffered from.</summary>
        private (string What, string Next) FindCause()
        {
            const float reach = 3.5f;
            ZombieController killer = session.Spawner == null ? null : session.Spawner.Spawned
                .Where(one => !one.Health.IsDead && one.Kind != CreatureKind.Prey && (one.transform.position - player.transform.position).sqrMagnitude < reach * reach)
                .OrderBy(one => (one.transform.position - player.transform.position).sqrMagnitude).FirstOrDefault();
            if (player.IsBurning) return ("You burned.", "Walk out of the flames at once. They go out after two seconds.");
            if (killer != null)
            {
                string name = Tutor.NameOf(killer.Species).ToLowerInvariant();
                return killer.IsAnimal ? ($"Killed by a {name}.", "Get into a house and close the door. Animals do not open doors.")
                    : ($"Torn apart by a {name}.", "Its arms go up before it strikes. Step back, and then hit.");
            }

            if (player.Thirst.IsEmpty) return ("You died of thirst.", "Three bottles a day. Every kitchen and every diner has some.");
            if (player.Hunger.IsEmpty) return ("You starved.", "Two meals a day. Fridges, markets and deer.");
            if (player.Heat.IsFreezing) return ("You froze to death.", "Get dry, get under a roof, and light a fire.");
            if (player.Wounds.HasFever) return ("The infection was faster.", "Disinfect every bite before you bandage it.");
            if (player.IsBleeding) return ("You bled to death.", "Red means bleeding. Press H and put a bandage on it, before anything else.");
            return ("Nobody saw how it happened.", "The next one will know better.");
        }

        /// <summary>Clear in the middle, and dark towards the edges.</summary>
        private static Texture2D CreateEdge()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % size + 0.5f) / size * 2f - 1f, y = (i / size + 0.5f) / size * 2f - 1f;
                float share = Mathf.SmoothStep(0.3f, 0.97f, Mathf.InverseLerp(0.15f, 1.1f, Mathf.Sqrt(x * x + y * y)));
                pixels[i] = new Color(0.05f, 0f, 0f, share);
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
