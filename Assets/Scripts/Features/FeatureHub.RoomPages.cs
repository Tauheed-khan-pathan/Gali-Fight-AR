using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FeatureHub.RoomPages — CREATE ROOM aur JOIN ROOM ke alag
/// professional pages (Tauheed 29 Dec 2026 21:53 IST): home par
/// click karne se alag page khule, saara kaam (naam, mode, code
/// likhna/badana, copy/share, start) usi page me ho, BACK button
/// ke saath. Asal logic wahi RoomManager/GameManager hai.
/// </summary>
public partial class FeatureHub
{
    private TMP_Text roomPageStatus;
    private TMP_Text roomPageCode;
    private TMP_Text roomPagePlayers;
    private Button roomPageStartBtn;
    private bool roomPageOpen;

    public void OpenCreateRoomPage()
    {
        Transform c = OpenPanel("CREATE ROOM", "users");
        roomPageOpen = true;

        FeatureUi.Card(c, "CreateCard", new Vector2(0.5f, 0.52f),
            new Vector2(1100f, 680f), FeatureUi.NeonCyanExact);
        FeatureUi.Text(c, "CreateNameLabel", "Your name", 36f,
            new Vector2(0.5f, 0.775f), new Vector2(880f, 52f),
            FontStyles.Bold, FeatureUi.NeonSilver, TextAlignmentOptions.Left);
        var name = FeatureUi.Input(c, "CreateNameInput", "Your name",
            new Vector2(0.5f, 0.705f), 16, 880f);
        name.text = PlayerProfileStore.Callsign;

        FeatureUi.Text(c, "CreateModeLabel", "Game mode", 36f,
            new Vector2(0.5f, 0.625f), new Vector2(880f, 52f),
            FontStyles.Bold, FeatureUi.NeonSilver, TextAlignmentOptions.Left);
        var modeBtns = new Button[GameModeCatalog.Modes.Length];
        for (int i = 0; i < modeBtns.Length; i++)
        {
            int index = i;
            modeBtns[i] = FeatureUi.Button(c, "CreateMode" + i,
                GameModeCatalog.Modes[i].Name,
                new Vector2(0.5f + (i - 1.5f) * 0.145f, 0.555f),
                GameModeCatalog.Selected == (GaliMode)i
                    ? FeatureUi.NeonCyanExact : FeatureUi.ButtonDark,
                new Vector2(262f, 84f), 27f);
            modeBtns[i].onClick.AddListener(() =>
            {
                GameModeCatalog.Select((GaliMode)index);
                for (int j = 0; j < modeBtns.Length; j++)
                    modeBtns[j].GetComponent<Image>().color =
                        j == index ? FeatureUi.NeonCyanExact : FeatureUi.ButtonDark;
            });
        }

        var createBtn = FeatureUi.Button(c, "CreateRoomPageButton",
            "CREATE ROOM", new Vector2(0.5f, 0.455f),
            FeatureUi.NeonCyanExact, new Vector2(560f, 104f), 42f);
        FeatureUi.ButtonIcon(createBtn, "users", Color.white, 48f);
        createBtn.onClick.AddListener(() =>
        {
            SaveRoomName(name.text);
            SetRoomPageStatus("Creating room...");
            RoomManager.Instance.ConnectToServer(name.text);
            RoomManager.Instance.CreateRoom();
        });

        roomPageCode = FeatureUi.Text(c, "CreateRoomCode", "", 64f,
            new Vector2(0.5f, 0.365f), new Vector2(880f, 90f),
            FontStyles.Bold, FeatureUi.NeonAmber);
        roomPageCode.textWrappingMode = TextWrappingModes.NoWrap;

        var copyBtn = FeatureUi.Button(c, "CreateCopyButton", "COPY CODE",
            new Vector2(0.385f, 0.285f), FeatureUi.ButtonDark,
            new Vector2(400f, 88f), 34f);
        FeatureUi.ButtonIcon(copyBtn, "copy", FeatureUi.NeonCyanExact, 42f);
        copyBtn.onClick.AddListener(() =>
        {
            string code = CurrentCode();
            if (string.IsNullOrEmpty(code)) { SetRoomPageStatus("Create the room first"); return; }
            GUIUtility.systemCopyBuffer = code;
            SetRoomPageStatus("Code copied! Send it to your friends.");
        });
        var shareBtn = FeatureUi.Button(c, "CreateShareButton", "SHARE",
            new Vector2(0.615f, 0.285f), FeatureUi.NeonRed,
            new Vector2(400f, 88f), 34f);
        FeatureUi.ButtonIcon(shareBtn, "share", Color.white, 42f);
        shareBtn.onClick.AddListener(ShareRoomCode);

        roomPagePlayers = FeatureUi.Text(c, "CreatePlayers", "", 36f,
            new Vector2(0.5f, 0.215f), new Vector2(880f, 52f),
            FontStyles.Bold, Color.white);
        roomPageStatus = FeatureUi.Text(c, "CreateStatus",
            "Pick a mode and create your room.", 34f,
            new Vector2(0.5f, 0.165f), new Vector2(1000f, 52f),
            FontStyles.Normal, FeatureUi.MutedText);

        roomPageStartBtn = FeatureUi.Button(c, "CreateStartButton",
            "START MATCH", new Vector2(0.78f, 0.135f),
            FeatureUi.Success, new Vector2(440f, 96f), 38f);
        FeatureUi.ButtonIcon(roomPageStartBtn, "play", Color.white, 44f);
        roomPageStartBtn.onClick.AddListener(() =>
        {
            if (!PhotonNetwork.InRoom) { SetRoomPageStatus("Create the room first"); return; }
            ClosePanel();
            if (GameManager.Instance != null) GameManager.Instance.StartMatch();
        });
        BuildRoomBackButton(c);
        RefreshRoomPage();
    }

    public void OpenJoinRoomPage()
    {
        Transform c = OpenPanel("JOIN ROOM", "users");
        roomPageOpen = true;

        FeatureUi.Card(c, "JoinCard", new Vector2(0.5f, 0.52f),
            new Vector2(1100f, 680f), FeatureUi.NeonRed);
        FeatureUi.Text(c, "JoinNameLabel", "Your name", 36f,
            new Vector2(0.5f, 0.775f), new Vector2(880f, 52f),
            FontStyles.Bold, FeatureUi.NeonSilver, TextAlignmentOptions.Left);
        var name = FeatureUi.Input(c, "JoinNameInput", "Your name",
            new Vector2(0.5f, 0.705f), 16, 880f);
        name.text = PlayerProfileStore.Callsign;

        FeatureUi.Text(c, "JoinCodeLabel", "Room code (from your friend)", 36f,
            new Vector2(0.5f, 0.625f), new Vector2(880f, 52f),
            FontStyles.Bold, FeatureUi.NeonSilver, TextAlignmentOptions.Left);
        var code = FeatureUi.Input(c, "JoinCodeInput", "CODE",
            new Vector2(0.5f, 0.555f), 8, 880f);
        code.onValueChanged.AddListener(v =>
        {
            string upper = v.ToUpperInvariant();
            if (upper != v) code.text = upper;
        });

        var joinBtn = FeatureUi.Button(c, "JoinRoomPageButton",
            "JOIN ROOM", new Vector2(0.5f, 0.445f),
            FeatureUi.NeonRed, new Vector2(560f, 104f), 42f);
        FeatureUi.ButtonIcon(joinBtn, "play", Color.white, 48f);
        joinBtn.onClick.AddListener(() =>
        {
            if (string.IsNullOrWhiteSpace(code.text))
            {
                SetRoomPageStatus("Write the room code first");
                return;
            }
            SaveRoomName(name.text);
            SetRoomPageStatus("Joining room " + code.text.Trim().ToUpperInvariant() + "...");
            RoomManager.Instance.ConnectToServer(name.text);
            RoomManager.Instance.JoinRoom(code.text);
        });

        roomPageCode = FeatureUi.Text(c, "JoinRoomCode", "", 54f,
            new Vector2(0.5f, 0.355f), new Vector2(880f, 80f),
            FontStyles.Bold, FeatureUi.NeonAmber);
        roomPagePlayers = FeatureUi.Text(c, "JoinPlayers", "", 36f,
            new Vector2(0.5f, 0.285f), new Vector2(880f, 52f),
            FontStyles.Bold, Color.white);
        roomPageStatus = FeatureUi.Text(c, "JoinStatus",
            "Ask your friend for the room code.", 34f,
            new Vector2(0.5f, 0.225f), new Vector2(1000f, 52f),
            FontStyles.Normal, FeatureUi.MutedText);
        roomPageStartBtn = null;
        BuildRoomBackButton(c);
        RefreshRoomPage();
    }

    private void BuildRoomBackButton(Transform c)
    {
        var back = FeatureUi.Button(c, "RoomBackButton", "BACK",
            new Vector2(0.22f, 0.135f), FeatureUi.ButtonDark,
            new Vector2(340f, 96f), 38f);
        var icon = FeatureUi.Icon(back.transform, "chevron",
            new Vector2(0.16f, 0.5f), 44f, FeatureUi.NeonCyanExact);
        icon.transform.localScale = new Vector3(-1f, 1f, 1f);
        var label = back.GetComponentInChildren<TMP_Text>();
        if (label != null)
            FeatureUi.Place(label.gameObject, new Vector2(0.60f, 0.5f),
                new Vector2(258f, 80f));
        back.onClick.AddListener(() =>
        {
            roomPageOpen = false;
            ClosePanel();
        });
    }

    private void SaveRoomName(string playerName)
    {
        if (string.IsNullOrWhiteSpace(playerName)) return;
        PlayerProfileStore.Save(playerName.Trim(),
            PlayerProfileStore.AvatarColorIndex,
            PlayerProfileStore.TeamColorIndex);
        if (UIManager.Instance != null)
            UIManager.Instance.SetPlayerName(playerName.Trim());
    }

    private void SetRoomPageStatus(string message)
    {
        if (roomPageStatus != null) roomPageStatus.text = message;
    }

    /// <summary>Room page par code/players live dikhao (Update se).</summary>
    private void RefreshRoomPage()
    {
        if (!roomPageOpen || panelRoot == null || !panelRoot.activeSelf)
            return;
        string code = CurrentCode();
        if (roomPageCode != null)
            roomPageCode.text = string.IsNullOrEmpty(code)
                ? "" : "ROOM CODE: " + code;
        if (roomPagePlayers != null)
            roomPagePlayers.text = PhotonNetwork.InRoom
                ? "Players in room: " + RoomManager.Instance.PlayerCount + " / 6"
                : "";
        if (roomPageStartBtn != null)
            roomPageStartBtn.gameObject.SetActive(PhotonNetwork.InRoom);
    }
}
