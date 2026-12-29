using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>Everything shown during a game. It only reads the game and never changes it.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameHud : MonoBehaviour
    {
        private const float SecondsBetweenRefreshes = 0.1f;
        private const float SecondsPerFpsCount = 0.5f;
        private const float NoticeSeconds = 2.5f;
        private const float StoryNoticeSeconds = 9f;
        private const float WeaponNoticeSeconds = 1f;
        private const float HordeNoticeSeconds = 7f;
        private const float HurtFadeSeconds = 0.6f;

        /// <summary>Smaller losses, such as hunger, would keep the screen red all the time.</summary>
        private const float VisibleDamage = 1f;

        private const float MiniMapSize = 170f;
        private const float MiniMapScale = 2.6f;
        private const float MapSize = 640f;

        /// <summary>The map is turned, so its corners reach further than its sides.</summary>
        private const float Diagonal = 1.44f;
        private const float Edge = 18f;

        private static readonly Color HealthColor = new Color(0.62f, 0.16f, 0.13f);
        private static readonly Color StaminaColor = new Color(0.62f, 0.55f, 0.22f);
        private static readonly Color HungerColor = new Color(0.55f, 0.34f, 0.16f);
        private static readonly Color ThirstColor = new Color(0.2f, 0.4f, 0.58f);
        private static readonly Color ExperienceColor = new Color(0.35f, 0.45f, 0.3f);

        private static readonly string[] ScreenDirections =
        {
            "top", "top right", "right", "bottom right", "bottom", "bottom left", "left", "top left"
        };

        [SerializeField] private GameSession session;
        [SerializeField] private PlayerCharacter player;

        private readonly List<SlotView> slots = new List<SlotView>();
        private readonly Dictionary<PlayerCharacter, StatBar> teammates = new Dictionary<PlayerCharacter, StatBar>();
        private LocalPlayerInput input;
        private StatBar health;
        private StatBar stamina;
        private StatBar hunger;
        private StatBar thirst;
        private StatBar experience;
        private Label kills;
        private Label clock;
        private Label weaponName;
        private Label rounds;
        private Label owned;
        private Label prompt;
        private VisualElement searchBar;
        private VisualElement searchFill;
        private Label notice;
        private Label weather;
        private Label heat;
        private VisualElement goalPanel;
        private Label goal;
        private StoryStage lastStage;
        private int lastParts;
        private Label downTitle;
        private Label downHint;
        private Label endTitle;
        private Label endHint;
        private VisualElement end;
        private VisualElement hurt;
        private VisualElement team;
        private VisualElement crafting;
        private VisualElement slotRow;
        private VisualElement mapCover;
        private MapView miniMap;
        private MapView map;
        private SurvivorScreen survivor;
        private HealthScreen healthScreen;
        private StorageScreen storageScreen;
        private VisualElement sleepCover;
        private Label sleepText;
        private VisualElement bodyPanel;
        private BodyView body;
        private PauseMenu pause;
        private float untilRefresh;
        private float fpsTime;
        private int fpsFrames;
        private int fps;
        private float noticeUntil;
        private float hurtLeft;
        private float sleepShown;
        private WeaponConfig lastWeapon;

        private void Start()
        {
            input = player.GetComponent<LocalPlayerInput>();
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.style.flexGrow = 1f;
            root.pickingMode = PickingMode.Ignore;

            root.Add(hurt = CreateHurtFrame());
            root.Add(sleepCover = CreateSleepCover());
            root.Add(CreateTopLeft());
            root.Add(CreateClock());
            root.Add(CreateVitals());
            root.Add(bodyPanel = CreateBody());
            root.Add(CreateWeapon());
            root.Add(slotRow = CreateSlotRow());
            root.Add(CreateMessages());
            root.Add(crafting = UiStyle.CreatePanel(12f));
            Place(crafting, right: Edge, top: Edge);
            crafting.style.width = 330f;
            AddMaps(root);
            root.Add(survivor = new SurvivorScreen(session, player, input));
            root.Add(storageScreen = new StorageScreen(player, input));
            root.Add(healthScreen = new HealthScreen(player, input));
            root.Add(end = CreateEnd());
            root.Add(pause = new PauseMenu(session));

            player.Noticed += notice => ShowNotice(TextOf(notice), NoticeSeconds);
            session.HordeComing += direction =>
                ShowNotice($"A horde is coming from the {DescribeDirection(direction)}", HordeNoticeSeconds);
            player.Health.Damaged += amount =>
            {
                if (amount >= VisibleDamage) hurtLeft = HurtFadeSeconds;
            };
        }

        private void Update()
        {
            hurtLeft = Mathf.Max(0f, hurtLeft - Time.deltaTime);
            float dying = player.IsNearDeath ? 0.25f + 0.2f * Mathf.Sin(Time.time * 7.4f) : 0f;
            hurt.style.opacity = Mathf.Max(dying, hurtLeft / HurtFadeSeconds);

            float dark = player.IsSleeping ? session.IsEverybodyAsleep ? 0.88f : 0.6f : 0f;
            sleepShown = Mathf.MoveTowards(sleepShown, dark, Time.deltaTime);
            sleepCover.style.opacity = sleepShown;
            CountFrames();
            RefreshMaps();
            untilRefresh -= Time.unscaledDeltaTime;
            if (untilRefresh > 0f) return;
            untilRefresh = SecondsBetweenRefreshes;
            RefreshStatus();
            RefreshWeapon();
            RefreshSlots();
            RefreshTeam();
            RefreshStory();
            RefreshCrafting();
            RefreshBuilding();
            RefreshMessages();
            bool isBagOpen = input.Panel == GamePanel.Bag && !player.Health.IsDead;
            UiStyle.Show(survivor, isBagOpen);
            if (isBagOpen) survivor.Refresh();
            bool isBoxOpen = input.Panel == GamePanel.Storage && !player.Health.IsDead;
            UiStyle.Show(storageScreen, isBoxOpen);
            if (isBoxOpen) storageScreen.Refresh();
            sleepText.text = session.IsEverybodyAsleep ? "Sleeping..." : "Waiting for the others to sleep";
            bool isHealthOpen = input.Panel == GamePanel.Health && !player.Health.IsDead;
            UiStyle.Show(healthScreen, isHealthOpen);
            if (isHealthOpen) healthScreen.Refresh();
            // Only while something is wrong.
            UiStyle.Show(bodyPanel, player.Wounds.HasAny && !isHealthOpen && !player.Health.IsDead);
            body.Refresh(player.Wounds);
            pause.Refresh();
        }

        private void CountFrames()
        {
            fpsFrames++;
            fpsTime += Time.unscaledDeltaTime;
            if (fpsTime < SecondsPerFpsCount) return;
            fps = Mathf.RoundToInt(fpsFrames / fpsTime);
            fpsFrames = 0;
            fpsTime = 0f;
        }

        // ---- Layout. Sizes are for a height of 720, which the panel scales to the screen. ----

        private static void Place(VisualElement element, float? left = null, float? right = null, float? top = null,
            float? bottom = null)
        {
            element.pickingMode = PickingMode.Ignore;
            element.style.position = Position.Absolute;
            if (left.HasValue) element.style.left = left.Value;
            if (right.HasValue) element.style.right = right.Value;
            if (top.HasValue) element.style.top = top.Value;
            if (bottom.HasValue) element.style.bottom = bottom.Value;
        }

        private static VisualElement CreateHurtFrame()
        {
            var frame = new VisualElement();
            Place(frame, 0f, 0f, 0f, 0f);
            UiStyle.SetBorder(frame, 26f, new Color(0.6f, 0.05f, 0.03f, 0.55f));
            frame.style.opacity = 0f;
            return frame;
        }

        /// <summary>Behind the bars and the clock, which stay readable.</summary>
        private VisualElement CreateSleepCover()
        {
            var cover = new VisualElement();
            Place(cover, 0f, 0f, 0f, 0f);
            cover.style.alignItems = Align.Center;
            cover.style.justifyContent = Justify.Center;
            cover.style.backgroundColor = new Color(0.01f, 0.01f, 0.03f);
            cover.style.opacity = 0f;
            cover.Add(sleepText = UiStyle.CreateText("", 26));
            Label hint = UiStyle.CreateText("Move to get up", 14);
            hint.style.color = UiStyle.Faint;
            cover.Add(hint);
            return cover;
        }

        private string TextOf(PlayerNotice notice)
        {
            switch (notice)
            {
                case PlayerNotice.NotTired: return "You can only sleep at night";
                case PlayerNotice.Danger: return "Not now, something is after you";
                case PlayerNotice.StillBleeding: return "Stop the bleeding first (H)";
                case PlayerNotice.TooManyZombies: return "Too many zombies around to sleep";
                case PlayerNotice.TooHungry: return "You are too hungry to sleep. Eat something first";
                case PlayerNotice.TooThirsty: return "You are too thirsty to sleep. Drink something first";
                case PlayerNotice.TooColdToSleep: return "You are freezing. Get warm before you sleep";
                case PlayerNotice.NoCar: return "That is for a car. Stand next to one";
                case PlayerNotice.CarIsFine: return "This car does not need that now";
                case PlayerNotice.NoWood: return "You have no wood";
                case PlayerNotice.BedTaken: return "Somebody sleeps here already";
                default: return player.BagName == "Pockets" ? "Pockets are full. Craft a bag (T)" : "Bag is full";
            }
        }

        private VisualElement CreateTopLeft()
        {
            var column = new VisualElement();
            Place(column, left: Edge, top: Edge);
            column.style.width = 200f;
            VisualElement panel = UiStyle.CreatePanel(8f);
            panel.Add(experience = new StatBar("Level 1", ExperienceColor, 18f));
            panel.Add(kills = UiStyle.CreateText("", 14, TextAnchor.MiddleLeft));
            kills.style.marginTop = 5f;
            column.Add(panel);
            column.Add(goalPanel = UiStyle.CreatePanel(8f));
            goalPanel.style.marginTop = 8f;
            goalPanel.style.borderLeftWidth = 3f;
            goalPanel.style.borderLeftColor = UiStyle.Warning;
            goalPanel.Add(goal = UiStyle.CreateText("", 13, TextAnchor.UpperLeft));
            goal.style.whiteSpace = WhiteSpace.Normal;
            column.Add(team = new VisualElement());
            team.style.marginTop = 8f;
            return column;
        }

        private VisualElement CreateClock()
        {
            var row = new VisualElement();
            Place(row, left: 0f, right: 0f, top: Edge);
            row.style.alignItems = Align.Center;
            VisualElement panel = UiStyle.CreatePanel(7f);
            panel.style.paddingLeft = panel.style.paddingRight = 16f;
            panel.Add(clock = UiStyle.CreateText("", 17));
            panel.Add(weather = UiStyle.CreateText("", 14));
            weather.style.color = UiStyle.Faint;
            row.Add(panel);
            return row;
        }

        private VisualElement CreateVitals()
        {
            VisualElement panel = UiStyle.CreatePanel(8f);
            Place(panel, left: Edge, bottom: Edge);
            panel.style.width = 200f;
            panel.Add(heat = UiStyle.CreateText("", 14, TextAnchor.MiddleLeft));
            heat.style.color = UiStyle.Warning;
            heat.style.marginBottom = 5f;
            heat.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(health = new StatBar("Health", HealthColor, 24f));
            panel.Add(stamina = new StatBar("Stamina", StaminaColor, 18f));
            panel.Add(hunger = new StatBar("Food", HungerColor, 18f));
            panel.Add(thirst = new StatBar("Water", ThirstColor, 18f));
            return panel;
        }

        /// <summary>Next to the bars.</summary>
        private VisualElement CreateBody()
        {
            VisualElement panel = UiStyle.CreatePanel(6f);
            Place(panel, left: Edge + 208f, bottom: Edge);
            panel.style.alignItems = Align.Center;
            panel.Add(body = new BodyView(0.42f, null));
            Label key = UiStyle.CreateText("H", 11);
            key.style.color = UiStyle.Faint;
            panel.Add(key);
            return panel;
        }

        private VisualElement CreateWeapon()
        {
            VisualElement panel = UiStyle.CreatePanel(10f);
            Place(panel, right: Edge, bottom: Edge);
            panel.style.width = 196f;
            panel.Add(weaponName = UiStyle.CreateText("", 16, TextAnchor.MiddleRight));
            panel.Add(rounds = UiStyle.CreateText("", 30, TextAnchor.MiddleRight));
            panel.Add(owned = UiStyle.CreateText("", 12, TextAnchor.MiddleRight));
            owned.style.color = UiStyle.Faint;
            return panel;
        }

        private void AddMaps(VisualElement root)
        {
            var painter = new MapPainter(ArenaNavMesh.World);
            root.Add(miniMap = new MapView(session, player, painter, session.MapMarks, MiniMapSize, MiniMapScale, false));
            Place(miniMap, right: Edge, top: Edge);

            mapCover = new VisualElement();
            Place(mapCover, 0f, 0f, 0f, 0f);
            mapCover.style.alignItems = Align.Center;
            mapCover.style.justifyContent = Justify.Center;
            mapCover.Add(map = new MapView(session, player, painter, session.MapMarks, MapSize,
                MapSize / (painter.Area.size.x * Diagonal), true));
            mapCover.Add(UiStyle.CreateText("Wheel  zoom     Drag  move     Click  set or remove a mark", 15));
            root.Add(mapCover);
        }

        private void RefreshMaps()
        {
            bool isMapOpen = input.Panel == GamePanel.Map && !player.Health.IsDead;
            // The crafting and building panels need its corner.
            bool isMiniMapOpen = input.Panel == GamePanel.None && !input.BuildMode.IsOpen && !player.Health.IsDead;
            UiStyle.Show(mapCover, isMapOpen);
            UiStyle.Show(miniMap, isMiniMapOpen);
            if (isMapOpen) map.Refresh();
            if (isMiniMapOpen) miniMap.Refresh();
        }

        private static VisualElement CreateSlotRow()
        {
            var row = new VisualElement();
            Place(row, left: 0f, right: 0f, bottom: Edge);
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.Center;
            return row;
        }

        private VisualElement CreateMessages()
        {
            var column = new VisualElement();
            Place(column, left: 0f, right: 0f, bottom: 170f);
            column.style.alignItems = Align.Center;
            column.Add(downTitle = UiStyle.CreateText("", 34));
            downTitle.style.color = new Color(0.95f, 0.3f, 0.22f);
            column.Add(downHint = UiStyle.CreateText("", 16));
            downHint.style.marginBottom = 10f;
            column.Add(prompt = UiStyle.CreateText("", 20));
            column.Add(searchBar = new VisualElement());
            searchBar.style.width = 220f;
            searchBar.style.height = 10f;
            searchBar.style.marginTop = 6f;
            searchBar.style.backgroundColor = UiStyle.Panel;
            searchBar.Add(searchFill = new VisualElement());
            searchFill.style.height = new Length(100f, LengthUnit.Percent);
            searchFill.style.backgroundColor = UiStyle.Warning;
            column.Add(notice = UiStyle.CreateText("", 20));
            notice.style.color = UiStyle.Warning;
            return column;
        }

        private VisualElement CreateEnd()
        {
            var cover = new VisualElement();
            Place(cover, 0f, 0f, 0f, 0f);
            cover.style.alignItems = Align.Center;
            cover.style.justifyContent = Justify.Center;
            cover.style.backgroundColor = new Color(0.08f, 0f, 0f, 0.55f);
            cover.Add(endTitle = UiStyle.CreateText("YOU DIED", 56));
            cover.Add(endHint = UiStyle.CreateText("", 20));
            return cover;
        }

        // ---- Content ----

        private void RefreshStatus()
        {
            health.Set(player.Health.Current, player.Health.Max);
            stamina.Set(player.Stamina.Current, player.Stamina.Max,
                player.Stamina.IsExhausted ? "exhausted" : player.IsCrouching ? "crouching"
                : player.IsWalkingSlowly ? "slow" : null);
            hunger.Set(player.Hunger.Current, player.Hunger.Max, player.Hunger.IsEmpty ? "starving" : null);
            thirst.Set(player.Thirst.Current, player.Thirst.Max, player.Thirst.IsEmpty ? "dehydrated" : player.IsDry ? "very thirsty" : null);
            experience.SetPlain($"Level {player.Experience.Level}", player.Experience.Points,
                player.Experience.PointsToNextLevel);
            kills.text = $"Kills  {session.Kills}";

            int minutes = Mathf.FloorToInt(session.Clock.Hour * 60f);
            string frames = GameSettings.IsFpsShown ? $"     {fps} FPS" : "";
            clock.text = $"Day {session.Clock.Day}     {minutes / 60:00}:{minutes % 60:00}{frames}";
            weather.text = $"{NameOf(session.Weather.Kind)}     {Mathf.RoundToInt(session.Weather.Temperature(session.Clock.Hour))} °C";
            string feeling = player.Health.IsDead ? "" : HealthScreen.DescribeHeat(player.Heat);
            UiStyle.Show(heat, feeling.Length > 0);
            heat.text = feeling;
            clock.style.color = session.Clock.IsNight ? UiStyle.Warning : UiStyle.Text;
        }

        private static string NameOf(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Storm: return "Thunderstorm";
                case WeatherKind.Heat: return "Heat wave";
                default: return kind.ToString();
            }
        }

        private void RefreshWeapon()
        {
            OwnedWeapon current = player.Weapons.Current;
            if (lastWeapon != null && lastWeapon != current.Config) ShowNotice(current.Config.DisplayName, WeaponNoticeSeconds);
            lastWeapon = current.Config;
            weaponName.text = current.Config.DisplayName;
            if (current.Melee != null)
            {
                rounds.text = current.Melee.CanBreak ? $"{current.Melee.HitsLeft} hits" : "";
            }
            else
            {
                string spare = player.Weapons.SpareRounds?.ToString() ?? "-";
                rounds.text = current.Gun.IsReloading ? "Reloading" : $"{current.Gun.Rounds} / {spare}";
            }

            rounds.style.fontSize = rounds.text.Length > 8 ? 22 : 30;
            UiStyle.Show(rounds, rounds.text.Length > 0);
            string others = string.Join(", ",
                player.Weapons.Owned.Where(weapon => weapon != current).Select(weapon => weapon.Config.DisplayName));
            owned.text = others.Length > 0 ? $"Q  {others}" : "";
        }

        private void RefreshSlots()
        {
            // A better bag adds slots. What is beyond the number keys is only in the bag.
            while (slots.Count < Mathf.Min(LocalPlayerInput.NumberKeys, player.Inventory.Slots.Count))
            {
                var slot = new SlotView($"{slots.Count + 1}") { pickingMode = PickingMode.Ignore };
                slots.Add(slot);
                slotRow.Add(slot);
            }

            for (int i = 0; i < slots.Count; i++) slots[i].Set(player.Inventory.Slots[i]);
        }

        private void RefreshStory()
        {
            Story story = session.Story == null ? null : session.Story.Progress;
            bool hasGoal = story != null && story.Stage != StoryStage.None && !session.IsOver;
            UiStyle.Show(goalPanel, hasGoal);
            if (!hasGoal) return;

            goal.text = DescribeGoal(story);
            if (story.Stage != lastStage)
            {
                string news = story.Stage == StoryStage.FindParts ? "The radio in the police station could call for help. Its parts must be somewhere in town. Search the boxes"
                    : story.Stage == StoryStage.HoldOut ? "Radio: \"We hear you! Get to the military base. And hurry, everything heard you.\""
                    : "Pilot: \"We are on the ground. Everybody in, now!\"";
                ShowNotice(news, StoryNoticeSeconds);
            }
            else if (story.Parts != lastParts)
            {
                string found = "";
                for (int i = 0; i < Story.PartCount; i++)
                {
                    if (story.HasPart(i) && (lastParts & (1 << i)) == 0) found = session.Story.Parts[i].name;
                }

                ShowNotice(story.HasAllParts ? $"{found}! That was the last part. Back to the radio!" : $"Found a part of the radio: {found}", StoryNoticeSeconds);
            }

            lastStage = story.Stage;
            lastParts = story.Parts;
        }

        private string DescribeGoal(Story story)
        {
            int seconds = Mathf.CeilToInt(story.SecondsLeft);
            if (story.Stage == StoryStage.HoldOut) return $"Hold out at the military base\nHelicopter in {seconds / 60}:{seconds % 60:00}";
            if (story.Stage == StoryStage.Landed) return "The helicopter is here!\nEverybody has to stand next to it";
            if (story.HasAllParts) return "Repair the radio in the police station";
            var lines = new List<string> { $"Search for the parts of the radio   {story.FoundCount} / {Story.PartCount}" };
            for (int i = 0; i < Story.PartCount; i++)
            {
                if (!story.HasPart(i)) lines.Add($"{session.Story.Parts[i].name}:  {session.Story.Parts[i].hint}");
            }

            return string.Join("\n", lines);
        }

        private void RefreshTeam()
        {
            foreach (PlayerCharacter gone in teammates.Keys.Where(other => !session.Players.Contains(other)).ToList())
            {
                teammates[gone].RemoveFromHierarchy();
                teammates.Remove(gone);
            }

            foreach (PlayerCharacter other in session.Players)
            {
                if (other == player) continue;
                if (!teammates.TryGetValue(other, out StatBar bar))
                {
                    bar = new StatBar(other.DisplayName, HealthColor, 18f);
                    teammates.Add(other, bar);
                    team.Add(bar);
                }

                bar.Set(other.Health.Current, other.Health.Max, other.Health.IsDead ? "dead" : other.IsDown ? "DOWN, help!" : null);
            }
        }

        private void RefreshCrafting()
        {
            bool isOpen = input.IsCraftingOpen && !player.Health.IsDead;
            UiStyle.Show(crafting, isOpen);
            if (!isOpen) return;

            crafting.Clear();
            crafting.Add(UiStyle.CreateText("Crafting", 20, TextAnchor.MiddleLeft));
            for (int i = 0; i < player.Recipes.Count; i++)
            {
                if (!player.CanLearn(i)) continue;
                RecipeConfig recipe = player.Recipes[i];
                string amount = recipe.Result.BagSlots > 0 ? $"{recipe.Result.BagSlots} slots" : $"x{recipe.ResultCount}";
                crafting.Add(CreateChoice($"{recipe.Result.DisplayName}  {amount}", recipe.Result.Picture, recipe.Ingredients,
                    i == input.SelectedRecipe, recipe.HasIngredients(player.Inventory)));
            }

            Label keys = UiStyle.CreateText("Wheel  choose     F  craft     T  close", 13, TextAnchor.MiddleLeft);
            keys.style.color = UiStyle.Faint;
            keys.style.marginTop = 8f;
            crafting.Add(keys);
        }

        // In the place of the crafting panel, because only one of them is ever open.
        private void RefreshBuilding()
        {
            BuildMode mode = input.BuildMode;
            if (!mode.IsOpen || player.Health.IsDead) return;

            UiStyle.Show(crafting, true);
            crafting.Clear();
            crafting.Add(UiStyle.CreateText("Building", 20, TextAnchor.MiddleLeft));
            for (int i = 0; i < player.Structures.Types.Count; i++)
            {
                StructureConfig type = player.Structures.Types[i];
                crafting.Add(CreateChoice(type.DisplayName, null, type.Cost, i == mode.Selected,
                    type.CanAfford(player.Inventory)));
            }

            string help = "Click  build     Tab  next     Wheel  turn     B  close";
            if (mode.Target != null)
            {
                Health state = mode.Target.Health;
                StructureConfig type = mode.Target.Config;
                string price = type.RepairItem == null ? "" : $" (1 {type.RepairItem.DisplayName})";
                help = $"{type.DisplayName}  {Mathf.CeilToInt(state.Current)} / {Mathf.CeilToInt(state.Max)}\n" +
                    $"Click  repair{price}     F  take down";
            }

            Label keys = UiStyle.CreateText(help, 13, TextAnchor.MiddleLeft);
            keys.style.color = mode.Target != null ? UiStyle.Warning : UiStyle.Faint;
            keys.style.marginTop = 8f;
            crafting.Add(keys);
        }

        private VisualElement CreateChoice(string title, Texture2D image, IReadOnlyList<RecipeConfig.Ingredient> ingredients,
            bool isSelected, bool isAffordable)
        {
            var row = new VisualElement();
            row.style.marginTop = 4f;
            row.style.paddingTop = row.style.paddingBottom = 3f;
            row.style.paddingLeft = row.style.paddingRight = 8f;
            UiStyle.SetCorners(row, 3f);
            if (isSelected) row.style.backgroundColor = UiStyle.Button;

            Label result = UiStyle.CreateText(title, 16, TextAnchor.MiddleLeft);
            string parts = string.Join("     ", ingredients.Select(part =>
                $"{part.item.DisplayName} {player.Inventory.Count(part.item)}/{part.count}"));
            Label cost = UiStyle.CreateText(parts, 13, TextAnchor.MiddleLeft);
            cost.style.color = UiStyle.Faint;
            var texts = new VisualElement();
            texts.Add(result);
            texts.Add(cost);
            if (image != null)
            {
                row.style.flexDirection = FlexDirection.Row;
                VisualElement picture = UiStyle.CreatePicture(34f);
                picture.style.marginRight = 8f;
                UiStyle.SetPicture(picture, image);
                row.Add(picture);
            }

            row.Add(texts);
            row.style.opacity = isAffordable ? 1f : 0.5f;
            return row;
        }

        private void ShowNotice(string text, float seconds)
        {
            notice.text = text;
            noticeUntil = Time.time + seconds;
        }

        /// <summary>As seen on the screen, because the camera looks at the town from a corner.</summary>
        private static string DescribeDirection(int direction)
        {
            int cameraTurn = Mathf.RoundToInt(Camera.main.transform.eulerAngles.y / 45f);
            return ScreenDirections[(direction - cameraTurn + 16) % 8];
        }

        private void RefreshMessages()
        {
            bool isDead = player.Health.IsDead;
            bool isSearching = player.SearchProgress > 0f;
            string verb = player.ReachableLoot?.Verb;
            bool isDown = player.IsDown && !isDead;
            UiStyle.Show(downTitle, isDown);
            UiStyle.Show(downHint, isDown);
            if (isDown)
            {
                downTitle.text = $"YOU ARE DOWN    {Mathf.CeilToInt(player.DownSecondsLeft)}";
                downHint.text = $"{player.Weapons.LastRounds} bullets left, and the last one is the end.\n"
                    + (session.IsSolo ? "Use a bandage or a first aid kit to get up."
                        : "A friend can help you up, or use a bandage or a first aid kit.");
            }

            if (isSearching && !player.IsTreating && player.ReachableLoot is PlayerCharacter friend) prompt.text = $"Helping {friend.DisplayName}...";
            else if (isSearching && !player.IsTreating && player.ReachableLoot is StoryItem) prompt.text = "Repairing the radio...";
            else if (isSearching) prompt.text = player.IsTreating ? "Treating the wound..." : "Searching...";
            else if (verb != null) prompt.text = $"E   {verb}";
            Vehicle car = player.Car;
            if (car != null && !isSearching)
            {
                string problem = car.Health <= 0f ? "The engine is broken. Use scrap to repair it.\n"
                    : car.Fuel <= 0f ? "The tank is empty. Use a fuel can.\n"
                    : car.IsStarting ? (car.Road.IsCold ? "The engine is cold and does not start yet...\n" : "Starting...\n")
                    : car.Road.IsHot ? "It is hot. Full power wears the engine down.\n"
                    : car.Road.IsWet ? "The road is wet and slippery.\n" : "";
                string keys = car.Driver == player ? "W S  drive     A D  steer     Space  brake     F  light     E  get out" : "E  get out";
                prompt.text = $"{problem}{Mathf.Abs(car.Speed) * 3.6f:0} km/h     Fuel {car.Fuel * 100f:0}%     Engine {car.Health * 100f:0}%{(car.IsGlassBroken && !car.IsOpen ? "     WINDOWS BROKEN" : "")}\n{keys}";
            }

            UiStyle.Show(prompt, !isDead && (isSearching || verb != null || car != null));
            UiStyle.Show(searchBar, !isDead && isSearching);
            searchFill.style.width = new Length(player.SearchProgress * 100f, LengthUnit.Percent);
            UiStyle.Show(notice, !isDead && Time.time < noticeUntil);

            UiStyle.Show(end, isDead || session.IsRescued);
            if (session.IsRescued)
            {
                endTitle.text = "RESCUED";
                endTitle.style.color = new Color(0.75f, 0.9f, 0.6f);
                end.style.backgroundColor = new Color(0f, 0.04f, 0.02f, 0.4f);
            }

            string result = session.IsRescued ? $"You survived {session.Clock.Day} days and {session.Kills} zombies.\n\n" : "";
            if (!session.IsOver) endHint.text = "Your team fights on";
            else if (session.IsReplica) endHint.text = result + "Waiting for the host to restart      Esc   Menu";
            else endHint.text = result + "Enter   Restart      Esc   Menu";
        }
    }
}
