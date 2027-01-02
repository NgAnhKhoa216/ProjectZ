using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using ProjectZ.Gameplay;
using ProjectZ.Network;
using ProjectZ.TownPlan;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>Main menu, LAN menu and lobby.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuScreen : MonoBehaviour
    {
        private const string NameKey = "PlayerName";
        private const float MusicVolume = 0.75f;
        private const float MusicFadeSeconds = 4f;

        [SerializeField] private RoomSession session;
        [SerializeField] private string gameScene = "Town";
        [SerializeField] private AudioClip hoverSound;
        [SerializeField] private AudioClip clickSound;

        private VisualElement shownPage;
        private VisualElement bookPage;
        private Difficulty difficulty;

        /// <summary>One line of buttons for each place where a game can begin.</summary>
        private readonly List<(Button Baby, Button Nightmare, Label Text)> choices = new List<(Button, Button, Label)>();

        private MenuBackdrop backdrop;
        private AudioSource music;
        private VisualElement mainPage;
        private VisualElement storyPage;
        private VisualElement endlessPage;

        /// <summary>The open one of the two above, or null.</summary>
        private VisualElement modePage;
        private VisualElement storyForm;
        private VisualElement endlessForm;
        private Button modeButton;
        private bool isRoomStory;
        private VisualElement lanPage;
        private VisualElement lobbyPage;
        private VisualElement settingsPage;
        private VisualElement lanForm;
        private VisualElement foundRooms;
        private VisualElement playerList;
        private TextField nameField;
        private TextField codeField;
        private TextField addressField;
        private TextField portField;
        private Label lanMessage;
        private Label lobbyMessage;
        private Label codeLabel;
        private Label addressLabel;
        private Button cancelButton;
        private Button readyButton;
        private Button startButton;
        private bool isLanOpen;

        /// <summary>What the room goes on with. Null for a new game.</summary>
        private SaveData roomSave;
        private bool isSettingsOpen;

        // After RoomSession.Awake, and once the document has its root.
        private void Start()
        {
            TownShapes.Prepare();
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.style.flexGrow = 1f;
            root.style.alignItems = Align.FlexStart;
            root.Add(backdrop = new MenuBackdrop());
            root.style.color = UiStyle.Text;
            root.Add(mainPage = CreateMainPage());
            root.Add(storyPage = CreateModePage(true));
            root.Add(endlessPage = CreateModePage(false));
            root.Add(settingsPage = Page("Settings"));
            settingsPage.Add(new SettingsPage(() => ShowSettings(false)));
            root.Add(lanPage = CreateLanPage());
            root.Add(lobbyPage = CreateLobbyPage());
            root.Add(bookPage = new SurvivalBook(() => ShowMode(null), null));
            UiStyle.Fill(bookPage);
            bookPage.style.backgroundColor = UiStyle.Cover;
            Choose(Difficulty.Baby);

            music = GetComponent<AudioSource>();
            music.volume = 0f;
            // After the music was found, because this adds a source of its own.
            new UiSounds(root, gameObject, hoverSound, clickSound);

            // A game that just ended left a message there.
            isLanOpen = session.Message.Length > 0;
            session.Changed += Refresh;
            Refresh();
        }

        private void Update()
        {
            backdrop.Advance(Time.unscaledDeltaTime);
            // Comes slowly, and follows the settings.
            music.volume = Mathf.MoveTowards(music.volume, MusicVolume * GameSettings.Music, Time.unscaledDeltaTime / MusicFadeSeconds);
        }

        private void Choose(Difficulty wanted)
        {
            difficulty = wanted;
            foreach ((Button baby, Button nightmare, Label text) in choices)
            {
                baby.EnableInClassList("z-choice--picked", wanted == Difficulty.Baby);
                nightmare.EnableInClassList("z-choice--picked", wanted == Difficulty.Nightmare);
                text.text = wanted == Difficulty.Baby ? "Fewer and weaker zombies, small hordes. A good way to learn."
                    : "Faster and stronger, and they come more than twice as often. You get hungry sooner.";
            }
        }

        private VisualElement CreateChoice()
        {
            var box = new VisualElement();
            box.style.marginTop = 12f;
            box.Add(UiStyle.CreateFaint("DIFFICULTY OF A NEW GAME", 12));
            VisualElement line = UiStyle.CreateLine();
            var baby = new Button(() => Choose(Difficulty.Baby)) { text = "BABY" };
            var nightmare = new Button(() => Choose(Difficulty.Nightmare)) { text = "NIGHTMARE" };
            baby.AddToClassList("z-choice");
            nightmare.AddToClassList("z-choice");
            nightmare.AddToClassList("z-choice--nightmare");
            line.Add(baby);
            line.Add(nightmare);
            box.Add(line);
            Label text = Text("", 13);
            text.style.color = UiStyle.Faint;
            text.style.height = 34f;
            box.Add(text);
            choices.Add((baby, nightmare, text));
            return box;
        }

        private void OnDestroy() => session.Changed -= Refresh;

        private VisualElement CreateMainPage()
        {
            VisualElement page = Page(null);
            VisualElement title = UiStyle.CreateLine();
            title.style.marginBottom = 26f;
            title.Add(UiStyle.CreateHead("PROJECT", 78));
            Label letter = UiStyle.CreateHead("Z", 78);
            letter.style.color = UiStyle.Bad;
            letter.style.marginLeft = 16f;
            title.Add(letter);
            page.Add(title);
            page.Add(CreateItem("STORY MODE", () => ShowMode(storyPage)));
            page.Add(CreateItem("ENDLESS SURVIVAL", () => ShowMode(endlessPage)));
            page.Add(CreateItem("LAN CO-OP", () => ShowLan(true)));
            page.Add(CreateItem("GUIDE BOOK", () => ShowMode(bookPage)));
            page.Add(CreateItem("SETTINGS", () => ShowSettings(true)));
            page.Add(CreateItem("EXIT GAME", UiStyle.ExitGame));
            Label version = UiStyle.CreateFaint($"Version {Application.version}     LAN {LanProtocol.Version}", 13);
            version.style.marginTop = 26f;
            page.Add(version);
            return page;
        }

        /// <summary>Alone in one of the two modes. Each has its own saved game.</summary>
        private VisualElement CreateModePage(bool withStory)
        {
            VisualElement page = Page(withStory ? "Story Mode" : "Endless Survival");
            page.Add(Text(DescribeMode(withStory), 15));
            SaveData saved = GameSaver.Read(false, withStory, out string problem);
            if (saved != null)
            {
                page.Add(UiStyle.CreateButton($"Continue   (Day {saved.day}, level {saved.player.level}, {saved.difficulty})",
                    () => GameSaver.Play(gameScene, saved, withStory, saved.difficulty), true));
            }

            page.Add(CreateChoice());
            page.Add(CreateStartButton("New Game", saved != null || problem.Length > 0,
                () => GameSaver.Play(gameScene, null, withStory, difficulty)));
            AddProblem(page, problem);
            page.Add(UiStyle.CreateButton("Back", () => ShowMode(null)));
            return page;
        }

        private static string DescribeMode(bool withStory) => withStory
            ? "Find the parts of a radio, call for help, and hold out until the helicopter lands."
            : "There is no rescue. How many days can you survive?";

        private void ShowMode(VisualElement page)
        {
            modePage = page;
            Refresh();
        }

        /// <summary>The part of the LAN page for whoever makes a room.</summary>
        private VisualElement CreateHostForm(bool withStory)
        {
            var form = new VisualElement();
            form.Add(Text(DescribeMode(withStory), 14));
            SaveData saved = GameSaver.Read(true, withStory, out string problem);
            if (saved != null)
            {
                form.Add(UiStyle.CreateButton($"Continue Saved Room   (Day {saved.day}, {saved.difficulty})", () => CreateRoom(saved), true));
            }

            form.Add(CreateStartButton("Create Room", saved != null || problem.Length > 0, () => CreateRoom(null)));
            AddProblem(form, problem);
            return form;
        }

        private void ChooseRoomMode(bool withStory)
        {
            isRoomStory = withStory;
            modeButton.text = $"Mode:  {(withStory ? "Story Mode" : "Endless Survival")}     (click to change)";
            UiStyle.Show(storyForm, withStory);
            UiStyle.Show(endlessForm, !withStory);
        }

        private static void AddProblem(VisualElement page, string problem)
        {
            if (problem.Length == 0) return;
            Label warning = Text(problem, 14);
            warning.style.color = UiStyle.Warning;
            page.Add(warning);
        }

        /// <summary>Asks once more when a saved game would be lost.</summary>
        private static Button CreateStartButton(string title, bool hasSave, Action start)
        {
            bool isSure = !hasSave;
            Button button = null;
            button = UiStyle.CreateButton(title, () =>
            {
                if (isSure)
                {
                    start();
                    return;
                }

                isSure = true;
                button.text = "Click again: your saved game will be lost";
            }, !hasSave);
            return button;
        }

        private VisualElement CreateLanPage()
        {
            VisualElement page = Page("LAN Co-op");
            lanForm = new VisualElement();
            page.Add(lanForm);

            nameField = UiStyle.CreateField("Your name", PlayerPrefs.GetString(NameKey, ""), PlayerName.MaxLength);
            lanForm.Add(nameField);
            lanForm.Add(modeButton = UiStyle.CreateButton("", () => ChooseRoomMode(!isRoomStory)));
            lanForm.Add(storyForm = CreateHostForm(true));
            lanForm.Add(endlessForm = CreateHostForm(false));
            ChooseRoomMode(true);
            lanForm.Add(CreateChoice());

            codeField = UiStyle.CreateField("Room code", "", RoomCode.Length);
            lanForm.Add(Spaced(codeField));
            lanForm.Add(UiStyle.CreateButton("Join by Code",
                () => session.JoinByCode(codeField.value, SaveName()), true));

            addressField = UiStyle.CreateField("Host address", "", 15);
            lanForm.Add(Spaced(addressField));
            portField = UiStyle.CreateField("Port", LanProtocol.GamePort.ToString(), 5);
            lanForm.Add(portField);
            lanForm.Add(UiStyle.CreateButton("Join by Address",
                () => session.JoinByAddress(addressField.value, portField.value, SaveName())));

            page.Add(lanMessage = Text("", 16));
            lanMessage.style.color = UiStyle.Warning;
            page.Add(foundRooms = new VisualElement());
            page.Add(cancelButton = UiStyle.CreateButton("Cancel", session.Leave));
            lanForm.Add(UiStyle.CreateButton("Back", () => ShowLan(false)));
            return page;
        }

        private VisualElement CreateLobbyPage()
        {
            VisualElement page = Page("Lobby");
            page.Add(codeLabel = UiStyle.CreateHead("", 44));
            page.Add(addressLabel = Text("", 15));
            page.Add(playerList = new VisualElement());
            page.Add(lobbyMessage = Text("", 16));
            lobbyMessage.style.color = UiStyle.Warning;
            page.Add(readyButton = UiStyle.CreateButton("Ready", ToggleReady, true));
            page.Add(startButton = UiStyle.CreateButton("", StartRoom));
            page.Add(UiStyle.CreateButton("Leave Room", session.Leave));
            page.Add(CreateRoles());
            return page;
        }

        private void Refresh()
        {
            bool inRoom = session.State == RoomState.InRoom;
            bool isBusy = session.State == RoomState.Searching || session.State == RoomState.Connecting;
            ShowPage(inRoom ? lobbyPage : isLanOpen ? lanPage : isSettingsOpen ? settingsPage : modePage ?? mainPage);

            UiStyle.Show(lanForm, !isBusy);
            UiStyle.Show(cancelButton, isBusy);
            lanMessage.text = session.Message;
            foundRooms.Clear();
            foreach (FoundRoom room in session.FoundRooms.Where(_ => !isBusy))
            {
                foundRooms.Add(UiStyle.CreateButton($"{room.Info.HostName}   {room.Address}   " +
                    $"{room.Info.Players}/{LanProtocol.MaxPlayers}", () => session.JoinFound(room, SaveName())));
            }

            if (inRoom) RefreshLobby();
            else hasChosenRole = false;
        }

        /// <summary>The new page slides in from the left.</summary>
        private void ShowPage(VisualElement page)
        {
            if (page == shownPage) return;
            shownPage = page;
            foreach (VisualElement one in new[] { mainPage, storyPage, endlessPage, settingsPage, lanPage, lobbyPage, bookPage }) UiStyle.Show(one, one == page);
            page.AddToClassList("z-page--away");
            // Once it has been drawn there, or it would not move.
            page.schedule.Execute(() => page.RemoveFromClassList("z-page--away")).StartingIn(20);
        }

        private void RefreshLobby()
        {
            codeLabel.text = session.Code == null ? "Joined by address" : $"Room {session.Code}";
            addressLabel.text = session.IsHost
                ? $"{(isRoomStory ? "Story Mode" : "Endless Survival")}, {(roomSave == null ? difficulty : roomSave.difficulty)}\nAddress: {string.Join(" or ", LanAddresses.Own())}   Port: {LanProtocol.GamePort}{DescribeSave()}"
                : "";
            lobbyMessage.text = session.Message;
            readyButton.text = IsLocalReady() ? "Not Ready" : "Ready";
            startButton.text = !session.IsHost ? "Waiting for the host"
                : session.CanStartGame ? "Start Game" : "Start Game (everyone must be ready)";
            startButton.SetEnabled(session.CanStartGame);

            // The one from the last time, as soon as the host knows this player.
            if (!hasChosenRole && session.Players.Any(player => player.Id == session.LocalId))
            {
                hasChosenRole = true;
                int last = PlayerPrefs.GetInt(RoleKey, 0);
                if (last > 0 && last < RoleTraits.Count) session.SetReady(false, (Role)last);
            }

            foreach ((Role one, VisualElement card) in roleCards) card.EnableInClassList("z-role--picked", one == LocalRole());
            playerList.Clear();
            foreach (LobbyPlayer player in session.Players)
            {
                string role = player.IsHost ? "   Host" : "";
                string self = player.Id == session.LocalId ? "   (you)" : "";
                string ready = player.IsReady ? "Ready" : "Not ready";
                string job = player.Role == Role.None ? "" : $"\n{RoleTraits.Of(player.Role).Name}";
                playerList.Add(Text($"{player.Name}{self}{role}   -   {ready}{job}", 18));
            }
        }

        /// <summary>Friends need the same name as before to get their things back.</summary>
        private string DescribeSave()
        {
            if (roomSave == null) return "";
            string names = string.Join(", ", roomSave.team.Select(saved => saved.name));
            return $"\nDay {roomSave.day}, with {(names.Length == 0 ? "nobody else" : names)}. Friends need the same name as before.";
        }

        private void CreateRoom(SaveData saved)
        {
            roomSave = saved;
            session.CreateRoom(SaveName());
        }

        private void StartRoom()
        {
            GameSaver.PrepareRoom(roomSave, isRoomStory, difficulty);
            session.StartGame();
        }

        private const string RoleKey = "PlayerRole";

        private void ToggleReady() => session.SetReady(!IsLocalReady(), LocalRole());

        private Role LocalRole() => session.Players.FirstOrDefault(player => player.Id == session.LocalId).Role;

        private void ChooseRole(Role role)
        {
            // A second click on the same one takes it back.
            role = LocalRole() == role ? Role.None : role;
            PlayerPrefs.SetInt(RoleKey, (int)role);
            session.SetReady(IsLocalReady(), role);
        }

        /// <summary>One card for each role, next to the list of players.</summary>
        private VisualElement CreateRoles()
        {
            var panel = new VisualElement();
            panel.style.position = Position.Absolute;
            panel.style.left = 462f;
            panel.style.top = panel.style.bottom = 0f;
            panel.style.width = 580f;
            panel.style.paddingLeft = panel.style.paddingRight = 14f;
            panel.style.backgroundColor = new Color(0.02f, 0.024f, 0.024f, 0.86f);
            panel.style.justifyContent = Justify.Center;
            panel.Add(UiStyle.CreateHead("CHOOSE A ROLE", 20));
            for (int i = 1; i < RoleTraits.Count; i++)
            {
                var role = (Role)i;
                RoleTraits traits = RoleTraits.Of(role);
                var card = new Button(() => ChooseRole(role)) { text = "" };
                card.AddToClassList("z-role");
                var picture = UiStyle.CreatePicture(74f);
                picture.AddToClassList("z-photo");
                picture.AddToClassList($"z-role-{role.ToString().ToLowerInvariant()}");
                card.Add(picture);
                var words = new VisualElement { pickingMode = PickingMode.Ignore };
                words.style.marginLeft = 12f;
                words.style.flexGrow = 1f;
                words.Add(UiStyle.CreateHead(traits.Name.ToUpperInvariant(), 18));
                words.Add(Line(traits.Special, UiStyle.Accent));
                words.Add(Line("+  " + traits.Pros, UiStyle.Good));
                words.Add(Line("-  " + traits.Cons, UiStyle.Bad));
                card.Add(words);
                panel.Add(card);
                roleCards.Add((role, card));
            }

            return panel;

            Label Line(string text, Color color)
            {
                Label label = UiStyle.CreateText(text, 13, TextAnchor.MiddleLeft);
                label.style.color = color;
                return label;
            }
        }

        private readonly List<(Role Role, VisualElement Card)> roleCards = new List<(Role, VisualElement)>();
        private bool hasChosenRole;

        private bool IsLocalReady() => session.Players.Any(player => player.Id == session.LocalId && player.IsReady);

        private void ShowLan(bool isOpen)
        {
            isLanOpen = isOpen;
            Refresh();
        }

        private void ShowSettings(bool isOpen)
        {
            isSettingsOpen = isOpen;
            Refresh();
        }

        private string SaveName()
        {
            string clean = PlayerName.Clean(nameField.value);
            nameField.SetValueWithoutNotify(clean);
            PlayerPrefs.SetString(NameKey, clean);
            return clean;
        }

        /// <summary>A dark strip from the top to the bottom, so that the picture behind it stays visible.</summary>
        /// <param name="title">Null for the first page, which has a larger one.</param>
        private static VisualElement Page(string title)
        {
            var page = new VisualElement();
            page.style.width = 440f;
            page.style.flexGrow = 1f;
            page.AddToClassList("z-page");
            page.style.paddingLeft = page.style.paddingRight = 34f;
            page.style.justifyContent = Justify.Center;
            page.style.backgroundColor = new Color(0.02f, 0.024f, 0.024f, 0.86f);
            page.style.borderLeftWidth = page.style.borderRightWidth = 1f;
            page.style.borderLeftColor = page.style.borderRightColor = UiStyle.Line;
            if (title != null) page.Add(UiStyle.CreateTitle(title, out _));
            return page;
        }

        private static Button CreateItem(string text, Action onClick)
        {
            var item = new Button(onClick) { text = text };
            item.AddToClassList("z-item");
            return item;
        }

        private static Label Text(string text, int size)
        {
            Label label = UiStyle.CreateText(text, size, TextAnchor.MiddleLeft);
            label.style.marginTop = label.style.marginBottom = 4f;
            return label;
        }

        private static VisualElement Spaced(VisualElement element)
        {
            element.style.marginTop = 16f;
            return element;
        }
    }
}
