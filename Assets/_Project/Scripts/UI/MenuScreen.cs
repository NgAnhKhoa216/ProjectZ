using System;
using System.Linq;
using ProjectZ.Core.Lan;
using ProjectZ.Network;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>Main menu, LAN menu and lobby.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuScreen : MonoBehaviour
    {
        private const string NameKey = "PlayerName";

        private static readonly Color PanelColor = new Color(0.1f, 0.11f, 0.12f, 0.95f);
        private static readonly Color ButtonColor = new Color(0.24f, 0.26f, 0.25f);
        private static readonly Color AccentColor = new Color(0.55f, 0.2f, 0.13f);
        private static readonly Color TextColor = new Color(0.88f, 0.86f, 0.8f);
        private static readonly Color InputTextColor = new Color(0.1f, 0.1f, 0.1f);
        private static readonly Color WarningColor = new Color(0.95f, 0.7f, 0.35f);

        [SerializeField] private RoomSession session;
        [SerializeField] private string gameScene = "Town";

        private VisualElement mainPage;
        private VisualElement lanPage;
        private VisualElement lobbyPage;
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

        // After RoomSession.Awake, and once the document has its root.
        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.style.flexGrow = 1f;
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.Center;
            root.style.color = TextColor;
            root.Add(mainPage = CreateMainPage());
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
            page.Add(TextButton("Single Player", () => SceneManager.LoadScene(gameScene), true));
            page.Add(TextButton("LAN Co-op", () => ShowLan(true)));
            page.Add(TextButton("Exit Game", Application.Quit));
            page.Add(Text($"LAN version {LanProtocol.Version}", 13));
            return page;
        }

        private VisualElement CreateLanPage()
        {
            VisualElement page = Page("LAN Co-op");
            lanForm = new VisualElement();
            page.Add(lanForm);

            nameField = Field("Your name", PlayerPrefs.GetString(NameKey, ""), PlayerName.MaxLength);
            lanForm.Add(nameField);
            lanForm.Add(TextButton("Create Room", () => session.CreateRoom(SaveName()), true));

            codeField = Field("Room code", "", RoomCode.Length);
            lanForm.Add(Spaced(codeField));
            lanForm.Add(TextButton("Join by Code", () => session.JoinByCode(codeField.value, SaveName()), true));

            addressField = Field("Host address", "", 15);
            lanForm.Add(Spaced(addressField));
            portField = Field("Port", LanProtocol.GamePort.ToString(), 5);
            lanForm.Add(portField);
            lanForm.Add(TextButton("Join by Address",
                () => session.JoinByAddress(addressField.value, portField.value, SaveName())));

            page.Add(lanMessage = Text("", 16));
            lanMessage.style.color = WarningColor;
            page.Add(foundRooms = new VisualElement());
            page.Add(cancelButton = TextButton("Cancel", session.Leave));
            lanForm.Add(TextButton("Back", () => ShowLan(false)));
            return page;
        }

        private VisualElement CreateLobbyPage()
        {
            VisualElement page = Page("Lobby");
            page.Add(codeLabel = Text("", 40));
            page.Add(addressLabel = Text("", 15));
            page.Add(playerList = new VisualElement());
            page.Add(lobbyMessage = Text("", 16));
            lobbyMessage.style.color = WarningColor;
            page.Add(readyButton = TextButton("Ready", ToggleReady, true));
            page.Add(startButton = TextButton("", session.StartGame));
            page.Add(TextButton("Leave Room", session.Leave));
            return page;
        }

        private void Refresh()
        {
            bool inRoom = session.State == RoomState.InRoom;
            bool isBusy = session.State == RoomState.Searching || session.State == RoomState.Connecting;
            Show(mainPage, !inRoom && !isLanOpen);
            Show(lanPage, !inRoom && isLanOpen);
            Show(lobbyPage, inRoom);

            Show(lanForm, !isBusy);
            Show(cancelButton, isBusy);
            lanMessage.text = session.Message;
            foundRooms.Clear();
            foreach (FoundRoom room in session.FoundRooms.Where(_ => !isBusy))
            {
                foundRooms.Add(TextButton($"{room.Info.HostName}   {room.Address}   " +
                    $"{room.Info.Players}/{LanProtocol.MaxPlayers}", () => session.JoinFound(room, SaveName())));
            }

            if (inRoom) RefreshLobby();
        }

        private void RefreshLobby()
        {
            codeLabel.text = session.Code == null ? "Joined by address" : $"Room {session.Code}";
            addressLabel.text = session.IsHost
                ? $"Address: {string.Join(" or ", LanAddresses.Own())}   Port: {LanProtocol.GamePort}"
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

        private void ToggleReady() => session.SetReady(!IsLocalReady());

        private bool IsLocalReady() => session.Players.Any(player => player.Id == session.LocalId && player.IsReady);

        private void ShowLan(bool isOpen)
        {
            isLanOpen = isOpen;
            Refresh();
        }

        private string SaveName()
        {
            string clean = PlayerName.Clean(nameField.value);
            nameField.SetValueWithoutNotify(clean);
            PlayerPrefs.SetString(NameKey, clean);
            return clean;
        }

        private static void Show(VisualElement element, bool isVisible) =>
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

        private static VisualElement Page(string title)
        {
            var page = new VisualElement();
            page.style.width = 460f;
            page.style.paddingTop = page.style.paddingBottom = 24f;
            page.style.paddingLeft = page.style.paddingRight = 28f;
            page.style.backgroundColor = PanelColor;
            Label heading = Text(title, 34);
            heading.style.marginBottom = 14f;
            page.Add(heading);
            return page;
        }

        private static Label Text(string text, int size)
        {
            var label = new Label(text);
            label.style.fontSize = size;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.marginTop = label.style.marginBottom = 4f;
            return label;
        }

        private static Button TextButton(string text, Action onClick, bool isAccent = false)
        {
            var button = new Button(onClick) { text = text };
            button.style.height = 40f;
            button.style.fontSize = 18;
            button.style.marginTop = 6f;
            button.style.color = TextColor;
            button.style.backgroundColor = isAccent ? AccentColor : ButtonColor;
            return button;
        }

        private static TextField Field(string label, string value, int maxLength)
        {
            var field = new TextField(label) { value = value, maxLength = maxLength };
            field.style.fontSize = 17;
            field.style.marginTop = 4f;
            field.labelElement.style.color = TextColor;
            // The theme's input box is light, so the menu's light text would be unreadable in it.
            field.Q(TextField.textInputUssName).style.color = InputTextColor;
            return field;
        }

        private static VisualElement Spaced(VisualElement element)
        {
            element.style.marginTop = 16f;
            return element;
        }
    }
}
