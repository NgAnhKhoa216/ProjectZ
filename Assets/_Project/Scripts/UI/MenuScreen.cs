using System;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using ProjectZ.Gameplay;
using ProjectZ.Network;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>Main menu, LAN menu and lobby.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuScreen : MonoBehaviour
    {
        private const string NameKey = "PlayerName";

        [SerializeField] private RoomSession session;
        [SerializeField] private string gameScene = "Town";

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
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.style.flexGrow = 1f;
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.Center;
            root.style.color = UiStyle.Text;
            root.Add(mainPage = CreateMainPage());
            root.Add(storyPage = CreateModePage(true));
            root.Add(endlessPage = CreateModePage(false));
            root.Add(settingsPage = Page("Settings"));
            settingsPage.Add(new SettingsPage(() => ShowSettings(false)));
            root.Add(lanPage = CreateLanPage());
            root.Add(lobbyPage = CreateLobbyPage());

            // A game that just ended left a message there.
            isLanOpen = session.Message.Length > 0;
            session.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy() => session.Changed -= Refresh;

        private VisualElement CreateMainPage()
        {
            VisualElement page = Page("PROJECT Z");
            page.Add(UiStyle.CreateButton("Story Mode", () => ShowMode(storyPage), true));
            page.Add(UiStyle.CreateButton("Endless Survival", () => ShowMode(endlessPage), true));
            page.Add(UiStyle.CreateButton("LAN Co-op", () => ShowLan(true)));
            page.Add(UiStyle.CreateButton("Settings", () => ShowSettings(true)));
            page.Add(UiStyle.CreateButton("Exit Game", UiStyle.ExitGame));
            page.Add(Text($"Version {Application.version}     LAN {LanProtocol.Version}", 13));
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
                page.Add(UiStyle.CreateButton($"Continue   (Day {saved.day}, level {saved.player.level})",
                    () => GameSaver.Play(gameScene, saved, withStory), true));
            }

            page.Add(CreateStartButton("New Game", saved != null || problem.Length > 0,
                () => GameSaver.Play(gameScene, null, withStory)));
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
                form.Add(UiStyle.CreateButton($"Continue Saved Room   (Day {saved.day})", () => CreateRoom(saved), true));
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
            page.Add(codeLabel = Text("", 40));
            page.Add(addressLabel = Text("", 15));
            page.Add(playerList = new VisualElement());
            page.Add(lobbyMessage = Text("", 16));
            lobbyMessage.style.color = UiStyle.Warning;
            page.Add(readyButton = UiStyle.CreateButton("Ready", ToggleReady, true));
            page.Add(startButton = UiStyle.CreateButton("", StartRoom));
            page.Add(UiStyle.CreateButton("Leave Room", session.Leave));
            return page;
        }

        private void Refresh()
        {
            bool inRoom = session.State == RoomState.InRoom;
            bool isBusy = session.State == RoomState.Searching || session.State == RoomState.Connecting;
            bool isFront = !inRoom && !isLanOpen && !isSettingsOpen;
            UiStyle.Show(mainPage, isFront && modePage == null);
            UiStyle.Show(storyPage, isFront && modePage == storyPage);
            UiStyle.Show(endlessPage, isFront && modePage == endlessPage);
            UiStyle.Show(settingsPage, !inRoom && !isLanOpen && isSettingsOpen);
            UiStyle.Show(lanPage, !inRoom && isLanOpen);
            UiStyle.Show(lobbyPage, inRoom);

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
        }

        private void RefreshLobby()
        {
            codeLabel.text = session.Code == null ? "Joined by address" : $"Room {session.Code}";
            addressLabel.text = session.IsHost
                ? $"{(isRoomStory ? "Story Mode" : "Endless Survival")}\nAddress: {string.Join(" or ", LanAddresses.Own())}   Port: {LanProtocol.GamePort}{DescribeSave()}"
                : "";
            lobbyMessage.text = session.Message;
            readyButton.text = IsLocalReady() ? "Not Ready" : "Ready";
            startButton.text = !session.IsHost ? "Waiting for the host"
                : session.CanStartGame ? "Start Game" : "Start Game (everyone must be ready)";
            startButton.SetEnabled(session.CanStartGame);

            playerList.Clear();
            foreach (LobbyPlayer player in session.Players)
            {
                string role = player.IsHost ? "   Host" : "";
                string self = player.Id == session.LocalId ? "   (you)" : "";
                string ready = player.IsReady ? "Ready" : "Not ready";
                playerList.Add(Text($"{player.Name}{self}{role}   -   {ready}", 20));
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
            GameSaver.PrepareRoom(roomSave, isRoomStory);
            session.StartGame();
        }

        private void ToggleReady() => session.SetReady(!IsLocalReady());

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

        private static VisualElement Page(string title)
        {
            var page = new VisualElement();
            page.style.width = 460f;
            page.style.paddingTop = page.style.paddingBottom = 24f;
            page.style.paddingLeft = page.style.paddingRight = 28f;
            page.style.backgroundColor = UiStyle.Panel;
            Label heading = Text(title, 34);
            heading.style.marginBottom = 14f;
            page.Add(heading);
            return page;
        }

        private static Label Text(string text, int size)
        {
            Label label = UiStyle.CreateText(text, size);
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
