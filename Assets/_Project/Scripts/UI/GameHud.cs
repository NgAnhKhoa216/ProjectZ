using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using ProjectZ.Gameplay;
using ProjectZ.TownPlan;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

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

        private const float MiniMapSize = 190f;
        private const float MiniMapScale = 2.6f;
        private const float MapSize = 610f;

        /// <summary>The map is turned by 45 degrees, so the land is as wide as this part of both sides together.</summary>
        private const float Diagonal = 0.57f;
        private const float Edge = 14f;
        private const float MessageBottom = 130f;

        private static readonly string[] ScreenDirections =
        {
            "top", "top right", "right", "bottom right", "bottom", "bottom left", "left", "top left"
        };

        [SerializeField] private GameSession session;
        [SerializeField] private PlayerCharacter player;

        private readonly List<SlotView> slots = new List<SlotView>();
        private readonly Dictionary<PlayerCharacter, StatBar> teammates = new Dictionary<PlayerCharacter, StatBar>();
        private LocalPlayerInput input;
        private VitalsView vitals;
        private StatBar experience;
        private Label kills;
        private Label clock;
        private Label day;
        private Label frames;
        private Label weaponName;
        private Label rounds;
        private Label owned;
        private VisualElement promptPanel;
        private Label promptKey;
        private Label prompt;
        private VisualElement car;
        private DashboardView dashboard;
        private float drivenSeconds;
        private Label carProblem;
        private VisualElement driverKeys;
        private VisualElement carWords;
        private VisualElement messages;
        private VisualElement noticePanel;
        private VisualElement searchBar;
        private VisualElement searchFill;
        private Label notice;
        private Label weather;
        private VisualElement moods;
        private string shownMoods = "";
        private readonly List<(string Text, bool IsBad)> words = new List<(string, bool)>();
        private SurvivalBook book;
        private Tutor tutor;
        private VisualElement lessonPanel;
        private Label lessonName;
        private Label lessonState;
        private Label lesson;
        private Label lessonHint;
        private int shownLesson = -1;
        private VisualElement newsPanel;
        private Label news;
        private float newsUntil;
        private VisualElement goalPanel;
        private Label goalState;
        private Label goal;
        private VisualElement[] goalParts;
        private StoryStage lastStage;
        private int lastParts;
        private Label downTitle;
        private Label downHint;
        private Label endTitle;
        private Label endHint;
        private VisualElement end;
        private VisualElement hurt;
        private VisualElement team;
        private VisualElement building;

        /// <summary>Everything that makes room for an open screen.</summary>
        private VisualElement play;
        private ScreenFrame frame;
        private CraftingScreen crafting;
        private VisualElement slotRow;
        private MapView miniMap;
        private MapView map;
        private MapScreen mapScreen;
        private SurvivorScreen survivor;
        private HealthScreen healthScreen;
        private VisualElement sleepCover;
        private Label sleepText;
        private VisualElement bodyPanel;
        private BodyView body;
        private PauseMenu pause;
        [Header("Set by Project Z > Set Up Prototype")]
        [SerializeField] private AudioClip hoverSound;
        [SerializeField] private AudioClip clickSound;

        [Tooltip("In the order of ArrivalKind. Without them there are pictures.")]
        [SerializeField] private VideoClip[] films = new VideoClip[0];

        private ArrivalFilm film;
        private Label throwable;
        private ArrivalView arrival;
        private ArrivalKind arrivalKind;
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
            // Not in the field: Unity makes this script while it loads the scene, before there can be elements.
            root.Add(play = new VisualElement());
            Place(play, 0f, 0f, 0f, 0f);
            play.Add(CreateTopLeft());
            play.Add(CreateTopRight());
            play.Add(CreateVitals());
            play.Add(CreateWeapon());
            play.Add(CreateBottom());
            root.Add(frame = new ScreenFrame(session, player, input));
            AddScreens();
            root.Add(messages = CreateMessages());
            root.Add(end = CreateEnd());
            root.Add(arrival = new ArrivalView(session.IsSolo));
            UiStyle.Show(arrival, false);
            root.Add(pause = new PauseMenu(session));
            new UiSounds(pause, gameObject, hoverSound, clickSound);
            tutor = new Tutor(session, player, input);
            tutor.Learned += ShowNews;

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
            RefreshArrival();
            // Needles must not jump.
            RefreshCar();
            untilRefresh -= Time.unscaledDeltaTime;
            if (untilRefresh > 0f) return;
            untilRefresh = SecondsBetweenRefreshes;
            RefreshStatus();
            RefreshWeapon();
            RefreshSlots();
            RefreshTeam();
            tutor.Tick(SecondsBetweenRefreshes);
            RefreshLesson();
            RefreshStory();
            RefreshMoods();
            RefreshBuilding();
            RefreshMessages();
            GamePanel open = player.Health.IsDead ? GamePanel.None : input.Panel;
            UiStyle.Show(play, open == GamePanel.None && input.ArrivalLeft <= 0f && !player.Health.IsDead && !session.IsRescued);
            // What the story says comes later.
            messages.style.opacity = input.ArrivalLeft > 0f ? 0f : 1f;
            messages.style.bottom = open == GamePanel.None ? MessageBottom : Edge + 30f;
            frame.Refresh(open);
            if (open == GamePanel.Book) book.Refresh();
            if (open == GamePanel.Bag) survivor.Refresh();
            else survivor.Close();
            if (open == GamePanel.Health) healthScreen.Refresh();
            else if (open == GamePanel.Crafting) crafting.Refresh();
            sleepText.text = session.IsEverybodyAsleep ? "Sleeping..." : "Waiting for the others to sleep";
            // Only while something is wrong.
            UiStyle.Show(bodyPanel, player.Wounds.HasAny && !player.Health.IsDead);
            body.Refresh(player.Wounds);
            pause.Refresh();
        }

        private const float GoalSeconds = 9f;
        private bool wasArriving;
        private int lastLevel;
        private bool IsStory => session.Story != null && session.Story.Progress.Stage != StoryStage.None;

        private void RefreshArrival()
        {
            // The host forgets it before everybody has seen the end.
            if (session.Arrival > 0 && session.Arrival <= 3) arrivalKind = (ArrivalKind)(session.Arrival - 1);
            bool isShown = input.ArrivalLeft > 0f;
            UiStyle.Show(arrival, isShown || input.IsArrivalDue);
            if (!isShown && input.IsArrivalDue)
            {
                // Without it a guest saw the whole team stand in the street for a moment.
                arrival.ShowWaiting(session.IsWaitingForHost);
                return;
            }

            bool isFilm = input.ArrivalLeft > LocalPlayerInput.SceneSeconds;
            if (isFilm && film == null && (int)arrivalKind < films.Length && films[(int)arrivalKind] != null) film = new ArrivalFilm(gameObject, films[(int)arrivalKind]);
            film?.SetVolume(1f);
            if (isFilm) arrival.Show(arrivalKind, input.ArrivalSeconds - input.ArrivalLeft, film);
            else if (isShown) arrival.ShowScene(arrivalKind, LocalPlayerInput.SceneSeconds - input.ArrivalLeft, IsStory);
            // It stays for a while when the game has begun.
            else if (wasArriving) ShowNotice(ArrivalView.GoalOf(arrivalKind, IsStory), GoalSeconds);
            wasArriving = isShown;
            if (isFilm || film == null) return;
            film.Stop();
            film = null;
        }

        // The volume outlives the scene.
        private void OnDestroy() => film?.Stop();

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
            cover.Add(sleepText = UiStyle.CreateHead("", 34, TextAnchor.MiddleCenter));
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
                case PlayerNotice.NoCar: return "That is for a car or a chainsaw. Stand next to a car, or take the saw";
                case PlayerNotice.CarIsFine: return "This car does not need that now";
                case PlayerNotice.BearTrap: return "A bear trap! Sit down and pull it open";
                case PlayerNotice.Poisoned: return "Venom! Disinfect the bite before the fever comes (H)";
                case PlayerNotice.OnFire: return "You are on fire! Get out of the flames";
                case PlayerNotice.GetOutFirst: return "Get out of the car first";
                case PlayerNotice.NoWood: return "You have no wood";
                case PlayerNotice.BedTaken: return "Somebody sleeps here already";
                default: return player.BagName == "Pockets" ? "Pockets are full. Craft a bag (T)" : "Bag is full";
            }
        }

        private VisualElement CreateTopLeft()
        {
            var column = new VisualElement();
            Place(column, left: Edge, top: Edge);
            column.style.width = 236f;
            VisualElement panel = UiStyle.CreatePanel(9f);
            panel.Add(experience = new StatBar("Level 1"));
            panel.Add(kills = UiStyle.CreateFaint("", 12));
            kills.style.marginTop = 4f;
            column.Add(panel);

            column.Add(lessonPanel = UiStyle.CreatePanel(10f));
            lessonPanel.style.marginTop = 8f;
            lessonPanel.style.borderLeftWidth = 3f;
            lessonPanel.style.borderLeftColor = UiStyle.Accent;
            VisualElement lessonTitle = UiStyle.CreateLine();
            lessonTitle.style.justifyContent = Justify.SpaceBetween;
            lessonTitle.Add(lessonName = UiStyle.CreateFaint("", 12));
            lessonTitle.Add(lessonState = UiStyle.CreateFaint("", 12));
            lessonPanel.Add(lessonTitle);
            lessonPanel.Add(lesson = UiStyle.CreateHead("", 20));
            lesson.style.whiteSpace = WhiteSpace.Normal;
            lessonPanel.Add(lessonHint = UiStyle.CreateText("", 13, TextAnchor.UpperLeft));
            lessonHint.style.whiteSpace = WhiteSpace.Normal;

            column.Add(newsPanel = CreateStrip());
            newsPanel.style.marginTop = 8f;
            newsPanel.Add(news = UiStyle.CreateText("", 13, TextAnchor.MiddleLeft));
            news.style.whiteSpace = WhiteSpace.Normal;
            news.style.color = UiStyle.Accent;
            UiStyle.Show(newsPanel, false);

            column.Add(goalPanel = UiStyle.CreatePanel(10f));
            goalPanel.style.marginTop = 8f;
            goalPanel.Add(UiStyle.CreateTitle("Rescue", out goalState));
            goalPanel.Add(goal = UiStyle.CreateText("", 14, TextAnchor.UpperLeft));
            goalParts = new VisualElement[Story.PartCount];
            for (int i = 0; i < goalParts.Length; i++)
            {
                goalPanel.Add(goalParts[i] = new VisualElement());
                goalParts[i].style.marginTop = 7f;
                goalParts[i].Add(UiStyle.CreateText("", 14, TextAnchor.UpperLeft));
                goalParts[i].Add(UiStyle.CreateFaint("", 12, TextAnchor.UpperLeft));
            }

            column.Add(team = new VisualElement());
            team.style.marginTop = 8f;
            return column;
        }

        /// <summary>Clock and weather, the small map, and what the player feels.</summary>
        private VisualElement CreateTopRight()
        {
            var column = new VisualElement();
            Place(column, right: Edge, top: Edge);
            column.style.alignItems = Align.FlexEnd;
            VisualElement panel = UiStyle.CreatePanel(8f);
            panel.style.width = MiniMapSize;
            panel.style.paddingLeft = panel.style.paddingRight = 11f;
            panel.style.flexDirection = FlexDirection.Row;
            panel.style.justifyContent = Justify.SpaceBetween;
            panel.style.alignItems = Align.Center;
            panel.Add(clock = UiStyle.CreateHead("", 30));
            var texts = new VisualElement();
            texts.Add(day = UiStyle.CreateText("", 13, TextAnchor.MiddleRight));
            texts.Add(weather = UiStyle.CreateFaint("", 12, TextAnchor.MiddleRight));
            panel.Add(texts);
            column.Add(panel);

            var painter = new MapPainter(ArenaNavMesh.World);
            column.Add(miniMap = new MapView(session, player, painter, session.MapMarks, MiniMapSize, MiniMapScale, false));
            miniMap.style.marginTop = 6f;
            map = new MapView(session, player, painter, session.MapMarks, MapSize, MapSize / ((painter.Area.size.x + painter.Area.size.z) * Diagonal), true);

            column.Add(building = UiStyle.CreatePanel(12f));
            building.style.width = 300f;
            building.style.marginTop = 6f;
            column.Add(moods = new VisualElement());
            moods.style.alignItems = Align.FlexEnd;
            moods.style.marginTop = 4f;
            column.Add(frames = UiStyle.CreateFaint("", 12, TextAnchor.MiddleRight));
            frames.style.marginTop = 5f;
            return column;
        }

        private VisualElement CreateVitals()
        {
            var column = new VisualElement();
            Place(column, left: Edge, bottom: Edge);
            column.style.width = 236f;
            column.Add(bodyPanel = CreateBody());
            VisualElement panel = UiStyle.CreatePanel(10f);
            panel.Add(vitals = new VitalsView(player));
            column.Add(panel);
            return column;
        }

        /// <summary>Above the bars.</summary>
        private VisualElement CreateBody()
        {
            VisualElement panel = UiStyle.CreatePanel(6f);
            panel.style.alignSelf = Align.FlexStart;
            panel.style.marginBottom = 6f;
            panel.style.flexDirection = FlexDirection.Row;
            panel.style.alignItems = Align.FlexEnd;
            panel.Add(body = new BodyView(0.42f, null));
            panel.Add(UiStyle.CreateKey("H"));
            return panel;
        }

        private VisualElement CreateWeapon()
        {
            VisualElement panel = UiStyle.CreatePanel(10f);
            Place(panel, right: Edge, bottom: Edge);
            panel.style.width = 190f;
            panel.Add(rounds = UiStyle.CreateHead("", 32, TextAnchor.MiddleRight));
            panel.Add(weaponName = UiStyle.CreateText("", 15, TextAnchor.MiddleRight));
            panel.Add(owned = UiStyle.CreateFaint("", 12, TextAnchor.MiddleRight));
            panel.Add(throwable = UiStyle.CreateText("", 13, TextAnchor.MiddleRight));
            throwable.style.color = UiStyle.Accent;
            return panel;
        }

        /// <summary>The dashboard of a car, and the first slots of the bag below it.</summary>
        private VisualElement CreateBottom()
        {
            var column = new VisualElement();
            Place(column, left: 0f, right: 0f, bottom: Edge);
            column.style.alignItems = Align.Center;
            column.Add(car = CreateDashboard());
            column.Add(slotRow = UiStyle.CreateLine());
            return column;
        }

        private VisualElement CreateDashboard()
        {
            var column = new VisualElement();
            column.style.marginBottom = 6f;
            column.style.alignItems = Align.Center;
            VisualElement words = UiStyle.CreatePanel(6f);
            words.Add(carProblem = UiStyle.CreateText("", 14));
            carProblem.style.color = UiStyle.Warning;
            words.Add(driverKeys = UiStyle.CreateKeys(("W S", "drive"), ("A D", "steer"), ("Space", "brake"), ("F", "light")));
            words.style.alignItems = Align.Center;
            words.style.marginBottom = 6f;
            column.Add(carWords = words);
            column.Add(dashboard = new DashboardView());
            return column;
        }

        private void AddScreens()
        {
            frame.AddScreen(GamePanel.Bag, survivor = new SurvivorScreen(session, player, input), ("Drag", "move, take or drop"), ("Click", "look at it"), ("Two clicks", "use, or move while something is open"),
                ("Right click", "drop"), ("F", "take all"));
            frame.AddScreen(GamePanel.Health, healthScreen = new HealthScreen(player, input), ("Click", "treat a part of the body with what you have"));
            frame.AddScreen(GamePanel.Crafting, crafting = new CraftingScreen(player, input), ("Wheel", "choose"), ("F", "craft"));
            frame.AddScreen(GamePanel.Map, mapScreen = new MapScreen(map), ("Wheel", "zoom"), ("Drag", "move"), ("Click", "set or remove a mark"));
            frame.AddScreen(GamePanel.Book, book = new SurvivalBook(null, session.Catalog), ("Wheel", "turn the page"), ("G", "close"));
        }

        private void RefreshMaps()
        {
            bool isMapOpen = input.Panel == GamePanel.Map && !player.Health.IsDead;
            // The building panel needs its corner.
            bool isMiniMapOpen = input.Panel == GamePanel.None && !input.BuildMode.IsOpen && !player.Health.IsDead;
            UiStyle.Show(miniMap, isMiniMapOpen);
            if (isMapOpen) mapScreen.Refresh();
            if (isMiniMapOpen) miniMap.Refresh();
        }

        private VisualElement CreateMessages()
        {
            var column = new VisualElement();
            Place(column, left: 0f, right: 0f, bottom: MessageBottom);
            column.style.alignItems = Align.Center;
            column.Add(downTitle = UiStyle.CreateHead("", 44, TextAnchor.MiddleCenter));
            downTitle.style.color = UiStyle.Bad;
            column.Add(downHint = UiStyle.CreateText("", 15));
            downHint.style.marginBottom = 10f;

            column.Add(noticePanel = CreateStrip());
            noticePanel.style.marginBottom = 8f;
            noticePanel.style.maxWidth = 620f;
            noticePanel.style.borderLeftWidth = 3f;
            noticePanel.style.borderLeftColor = UiStyle.Accent;
            noticePanel.Add(notice = UiStyle.CreateText("", 16));

            column.Add(promptPanel = CreateStrip());
            promptPanel.Add(promptKey = UiStyle.CreateKey("E"));
            promptPanel.Add(prompt = UiStyle.CreateText("", 17));
            prompt.style.marginLeft = prompt.style.marginRight = 8f;
            column.Add(searchBar = new VisualElement());
            searchBar.style.width = 220f;
            searchBar.style.height = 4f;
            searchBar.style.marginTop = 5f;
            searchBar.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            searchBar.Add(searchFill = new VisualElement());
            searchFill.style.height = new Length(100f, LengthUnit.Percent);
            searchFill.style.backgroundColor = UiStyle.Accent;
            return column;
        }

        /// <summary>Dark behind a line of text, which has to be readable on grass and in snow.</summary>
        private static VisualElement CreateStrip()
        {
            VisualElement strip = UiStyle.CreatePanel(6f);
            strip.style.paddingLeft = strip.style.paddingRight = 10f;
            strip.style.flexDirection = FlexDirection.Row;
            strip.style.alignItems = Align.Center;
            return strip;
        }

        private VisualElement CreateEnd()
        {
            var cover = new VisualElement();
            Place(cover, 0f, 0f, 0f, 0f);
            cover.style.alignItems = Align.Center;
            cover.style.justifyContent = Justify.Center;
            cover.style.backgroundColor = new Color(0.07f, 0f, 0f, 0.72f);
            cover.Add(endTitle = UiStyle.CreateHead("YOU DIED", 84, TextAnchor.MiddleCenter));
            cover.Add(endHint = UiStyle.CreateText("", 18));
            return cover;
        }

        // ---- Content ----

        private void RefreshStatus()
        {
            vitals.Refresh();
            int free = player.FreePoints;
            if (lastLevel > 0 && player.Experience.Level > lastLevel) ShowNotice("Level up! Press I and use the point on a skill", NoticeSeconds);
            lastLevel = player.Experience.Level;
            experience.SetPlain(free > 0 ? $"Level {player.Experience.Level}   +{free} (I)" : $"Level {player.Experience.Level}", player.Experience.Points,
                player.Experience.PointsToNextLevel);
            kills.text = $"{session.Kills} zombies killed     {session.Difficulty}";

            int minutes = Mathf.FloorToInt(session.Clock.Hour * 60f);
            clock.text = $"{minutes / 60:00}:{minutes % 60:00}";
            day.text = $"Day {session.Clock.Day}";
            weather.text = $"{NameOf(session.Weather.Kind)}  {Mathf.RoundToInt(session.Weather.Temperature(session.Clock.Hour))} °C";
            frames.text = GameSettings.IsFpsShown ? $"{fps} FPS" : "";
            clock.style.color = session.Clock.IsNight ? UiStyle.Warning : UiStyle.Text;
        }

        private static string UseText(ItemConfig item) => item == null || !item.IsConsumed ? "Treating the wound..." : item.HungerRestored > 0f ? "Eating..."
            : item.ThirstRestored > 0f ? "Drinking..." : "Taking pills...";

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
                rounds.text = current.Config.IsMotor ? $"Fuel {Mathf.CeilToInt(100f * current.Melee.HitsLeft / current.Melee.MaxHits)}%"
                    : current.Melee.CanBreak ? $"{current.Melee.HitsLeft} hits" : "";
            }
            else
            {
                string spare = player.Weapons.SpareRounds?.ToString() ?? "-";
                rounds.text = current.Gun.IsReloading ? "Reloading" : $"{current.Gun.Rounds} / {spare}";
            }

            rounds.style.fontSize = rounds.text.Length > 8 ? 26 : 32;
            UiStyle.Show(rounds, rounds.text.Length > 0);
            string others = string.Join(", ",
                player.Weapons.Owned.Where((weapon, i) => weapon != current && (i > 0 || player.Weapons.Owned.Count <= PlayerWeapons.SlotCount)).Select(weapon => weapon.Config.DisplayName));
            owned.text = others.Length > 0 ? $"Q  {others}" : "";
            ItemConfig next = input.NextThrow;
            UiStyle.Show(throwable, next != null);
            if (next != null) throwable.text = $"V  {next.DisplayName} x{player.Inventory.Slots.Where(slot => slot.Item == next).Sum(slot => slot.Count)}";
        }

        private void RefreshSlots()
        {
            // A better bag adds slots. What is beyond the number keys is only in the bag.
            while (slots.Count < Mathf.Min(LocalPlayerInput.NumberKeys, player.Inventory.Slots.Count))
            {
                var slot = new SlotView($"{slots.Count + 1}");
                slots.Add(slot);
                slotRow.Add(slot);
            }

            for (int i = 0; i < slots.Count; i++) slots[i].Set(player.Inventory.Slots[i]);
        }

        private void ShowNews(IReadOnlyList<string> things)
        {
            const float seconds = 6f;
            news.text = $"New in your guide book (G): {string.Join(", ", things)}";
            newsUntil = Time.time + seconds;
        }

        /// <summary>The first hours, one step at a time.</summary>
        private void RefreshLesson()
        {
            const string end = "You know how to live here now. The rest is up to you";
            UiStyle.Show(newsPanel, Time.time < newsUntil);
            Scenario scenario = session.Scenario;
            bool isShown = scenario != null && !scenario.IsOver && !session.IsOver;
            UiStyle.Show(lessonPanel, isShown);
            if (scenario == null) return;
            if (shownLesson >= 0 && scenario.IsOver && shownLesson < scenario.Index) ShowNotice(end, StoryNoticeSeconds);
            bool isSame = shownLesson == scenario.Index;
            shownLesson = scenario.Index;
            if (!isShown || isSame) return;
            lessonName.text = scenario.Name.ToUpperInvariant();
            lessonState.text = $"{scenario.Index + 1} / {scenario.Steps.Count}";
            lesson.text = scenario.Current.Title;
            lessonHint.text = scenario.Current.Hint;
        }

        private void RefreshStory()
        {
            Story story = session.Story == null ? null : session.Story.Progress;
            bool hasGoal = story != null && story.Stage != StoryStage.None && !session.IsOver;
            UiStyle.Show(goalPanel, hasGoal);
            if (!hasGoal) return;

            ShowGoal(story);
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

        private void ShowGoal(Story story)
        {
            int seconds = Mathf.CeilToInt(story.SecondsLeft);
            bool isSearching = story.Stage == StoryStage.FindParts && !story.HasAllParts;
            goalState.text = isSearching ? $"{story.FoundCount} / {Story.PartCount}"
                : story.Stage == StoryStage.HoldOut ? $"{seconds / 60}:{seconds % 60:00}" : "";
            goal.text = isSearching ? "Search for the parts of the radio"
                : story.Stage == StoryStage.HoldOut ? "Hold out at the military base until the helicopter comes"
                : story.Stage == StoryStage.Landed ? "The helicopter is here! Everybody has to stand next to it"
                : "Repair the radio in the police station";
            for (int i = 0; i < goalParts.Length; i++)
            {
                // One thing after the other: the parts come when the first hours are over.
                UiStyle.Show(goalParts[i], isSearching && (session.Scenario == null || session.Scenario.IsOver));
                bool isFound = story.HasPart(i);
                var title = (Label)goalParts[i][0];
                var hint = (Label)goalParts[i][1];
                title.text = session.Story.Parts[i].name;
                title.style.color = isFound ? UiStyle.Good : UiStyle.Text;
                hint.text = isFound ? "Found" : session.Story.Parts[i].hint;
            }
        }

        /// <summary>One label for each thing that is wrong, below the map.</summary>
        private void RefreshMoods()
        {
            if (player.Health.IsDead) words.Clear();
            else Feelings.Describe(player, words);
            if (player.IsCrouching) words.Add(("Crouching", false));
            else if (player.IsWalkingSlowly) words.Add(("Walking slowly", false));
            string all = string.Join(",", words.Select(word => word.Text));
            if (all == shownMoods) return;
            shownMoods = all;
            moods.Clear();
            foreach ((string text, bool isBad) in words)
            {
                VisualElement mood = CreateStrip();
                mood.style.paddingTop = mood.style.paddingBottom = 3f;
                mood.style.marginTop = 3f;
                mood.style.borderRightWidth = 3f;
                mood.style.borderRightColor = isBad ? UiStyle.Bad : UiStyle.Warning;
                mood.Add(UiStyle.CreateText(text, 13));
                moods.Add(mood);
            }
        }

        private void RefreshTeam()
        {
            foreach (PlayerCharacter gone in teammates.Keys.Where(other => !session.Players.Contains(other)).ToList())
            {
                teammates[gone].parent.RemoveFromHierarchy();
                teammates.Remove(gone);
            }

            foreach (PlayerCharacter other in session.Players)
            {
                if (other == player) continue;
                if (!teammates.TryGetValue(other, out StatBar bar))
                {
                    bar = new StatBar(other.DisplayName);
                    VisualElement panel = UiStyle.CreatePanel(7f);
                    panel.style.marginBottom = 4f;
                    panel.Add(bar);
                    teammates.Add(other, bar);
                    team.Add(panel);
                }

                bar.Set(other.Health.Current, other.Health.Max, other.Health.IsDead ? "dead" : other.IsDown ? "DOWN, help!" : null);
            }
        }

        private void RefreshBuilding()
        {
            BuildMode mode = input.BuildMode;
            bool isOpen = mode.IsOpen && !player.Health.IsDead;
            UiStyle.Show(building, isOpen);
            // The list needs their place.
            UiStyle.Show(moods, !isOpen);
            if (!isOpen) return;

            building.Clear();
            building.Add(UiStyle.CreateTitle("Building", out _));
            for (int i = 0; i < player.Structures.Types.Count; i++)
            {
                StructureConfig type = player.Structures.Types[i];
                building.Add(CreateChoice(type, i == mode.Selected));
            }

            VisualElement keys;
            if (mode.Target != null)
            {
                Health state = mode.Target.Health;
                StructureConfig type = mode.Target.Config;
                Label target = UiStyle.CreateText($"{type.DisplayName}  {Mathf.CeilToInt(state.Current)} / {Mathf.CeilToInt(state.Max)}", 14, TextAnchor.MiddleLeft);
                target.style.color = UiStyle.Warning;
                target.style.marginTop = 10f;
                building.Add(target);
                string price = type.RepairItem == null ? "" : $" (1 {type.RepairItem.DisplayName})";
                keys = UiStyle.CreateKeys(("Click", $"repair{price}"), ("F", "take down"));
            }
            else
            {
                keys = UiStyle.CreateKeys(("Click", "build"), ("Tab", "next"), ("Wheel", "turn"), ("B", "close"));
            }

            keys.style.marginTop = 8f;
            building.Add(keys);
        }

        private VisualElement CreateChoice(StructureConfig type, bool isSelected)
        {
            var row = new VisualElement();
            row.style.paddingTop = row.style.paddingBottom = 4f;
            row.style.paddingLeft = row.style.paddingRight = 8f;
            if (isSelected) row.style.backgroundColor = UiStyle.Selected;
            row.Add(UiStyle.CreateText(type.DisplayName, 15, TextAnchor.MiddleLeft));
            row.Add(UiStyle.CreateFaint(string.Join("     ", type.Cost.Select(part =>
                $"{part.item.DisplayName} {player.Inventory.Count(part.item)}/{part.count}")), 12));
            row.style.opacity = type.CanAfford(player.Inventory) ? 1f : 0.5f;
            return row;
        }

        private void ShowNotice(string text, float seconds)
        {
            notice.text = text;
            noticeUntil = Time.time + seconds + input.ArrivalLeft;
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
            else if (isSearching && player.Work != PlayerWork.None) prompt.text = player.Work == PlayerWork.Refueling ? "Pouring fuel into the tank..." : player.Work == PlayerWork.Freeing ? "Pulling the jaws apart..." : "Repairing the car...";
            else if (isSearching) prompt.text = player.IsTreating ? UseText(player.UsedItem) : "Searching...";
            else if (player.Car != null) prompt.text = "Get out";
            else if (verb != null) prompt.text = verb;

            UiStyle.Show(promptKey, !isSearching);
            // An open screen has its own keys.
            UiStyle.Show(promptPanel, !isDead && (isSearching || (verb != null || player.Car != null) && input.Panel == GamePanel.None));
            UiStyle.Show(searchBar, !isDead && isSearching);
            searchFill.style.width = new Length(player.SearchProgress * 100f, LengthUnit.Percent);
            UiStyle.Show(noticePanel, !isDead && Time.time < noticeUntil);

            UiStyle.Show(end, isDead || session.IsRescued);
            if (session.IsRescued)
            {
                endTitle.text = "RESCUED";
                endTitle.style.color = new Color(0.75f, 0.9f, 0.6f);
                end.style.backgroundColor = new Color(0f, 0.04f, 0.02f, 0.4f);
            }

            ShowEnd();
        }

        private void RefreshCar()
        {
            Vehicle used = player.Car;
            UiStyle.Show(car, used != null && !player.Health.IsDead);
            drivenSeconds = used == null ? 0f : drivenSeconds + Time.deltaTime;
            if (used == null)
            {
                messages.style.marginBottom = 0f;
                return;
            }

            dashboard.Refresh(used, session.Clock.Hour, session.Weather.Temperature(session.Clock.Hour));
            string problem = used.Health <= 0f ? "The engine is broken. Use scrap to repair it"
                : used.Fuel <= 0f ? "The tank is empty. Use a fuel can"
                : used.IsStarting ? (used.Road.IsCold ? "The engine is cold and does not start yet..." : "Starting...")
                : used.IsGlassBroken && !used.IsOpen ? "The windows are broken"
                : used.IsStuck ? "Stuck in the snow! Go to and fro: W, S, W, S"
                : used.Road.IsSnowy ? "There is snow on the road. Keep moving, or you get stuck"
                : used.Road.IsHot ? "It is hot. Full power wears the engine down"
                : used.Road.IsWet ? "The road is wet and slippery" : "";
            carProblem.text = problem;
            UiStyle.Show(carProblem, problem.Length > 0);
            // Long enough to read them.
            const float secondsWithKeys = 12f;
            bool hasKeys = used.Driver == player && drivenSeconds < secondsWithKeys;
            UiStyle.Show(driverKeys, hasKeys);
            UiStyle.Show(carWords, hasKeys || problem.Length > 0);
            // Above everything that belongs to the car.
            messages.style.marginBottom = 132f + (problem.Length > 0 ? 30f : 0f) + (hasKeys ? 30f : 0f);
        }

        private void ShowEnd()
        {
            string result = session.IsRescued ? $"You survived {session.Clock.Day} days and {session.Kills} zombies.\n\n" : "";
            if (!session.IsOver) endHint.text = "Your team fights on";
            else if (session.IsReplica) endHint.text = result + "Waiting for the host to restart      Esc   Menu";
            else endHint.text = result + "Enter   Restart      Esc   Menu";
        }
    }
}
