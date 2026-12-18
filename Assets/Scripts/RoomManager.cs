using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using System;

/// <summary>
/// RoomManager — Photon server se connect karta hai aur 4-letter room code
/// se private room create / join karwata hai.
/// Ek dost "Create Room" dabayega, code milega (jaise "K7PX"),
/// baaki dost wahi code daal kar usi room me aa jayenge.
///
/// PERFORMANCE TECHNIQUE:
/// - Network rate kam rakha hai: SendRate 20, SerializationRate 10.
///   Phone ki position 30 baar/second bhejna zaroorat se zyada hai;
///   10 baar/second + interpolation se movement smooth dikhta hai aur
///   mobile data + battery dono bachte hain. Slow internet par bhi
///   match atakta nahi.
/// - PlayerTtl 60 second: beech match me net kat jaye to player 60 second
///   tak room me "reserved" rehta hai aur ReconnectAndRejoin se wapas
///   aa sakta hai — score/health bache rehte hain.
/// - Room code ka char buffer pehle se bana hai (static), har baar naya
///   array nahi banta. Waise bhi ye menu-time ka kaam hai, gameplay ka nahi.
/// - Create-room fail par retry ki hadd hai (5 baar). Pehle bina hadd ke
///   retry tha — server down ho to infinite loop ban sakta tha (bug).
/// Player ko dikhne wale saare message English me hain (game English-only hai).
/// </summary>
public class RoomManager : MonoBehaviourPunCallbacks
{
    public static RoomManager Instance { get; private set; }

    [Header("Room settings")]
    [SerializeField] private byte maxPlayers = 6;          // 2-6 player
    [SerializeField] private string gameVersion = "1.0";   // version alag = alag matchmaking pool

    private const int MaxCreateRetries = 5;
    private const int PlayerTtlMs = 60000;      // disconnect ke baad 60s tak jagah reserved
    private const int EmptyRoomTtlMs = 10000;   // khaali room 10s me band

    // UI ko khabar dene ke liye events (UIManager inhe sunta hai)
    public event Action OnConnectedToServer;
    public event Action<string> OnRoomCreated;   // room code bhejta hai
    public event Action OnJoinedRoomEvent;
    public event Action OnLeftRoomEvent;
    public event Action<string> OnRoomError;     // error message bhejta hai
    public event Action OnPlayerCountChanged;

    public string CurrentRoomCode { get; private set; }
    public int PlayerCount => PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 0;
    public bool IsMasterClient => PhotonNetwork.IsMasterClient;

    private int createRetries;
    private bool wasInRoom;            // disconnect par rejoin try karna hai ya nahi
    private bool reconnectAttempted;   // ek baar se zyada auto-reconnect nahi

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Scene sabke phone par ek saath load ho (master client load karega)
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.GameVersion = gameVersion;

        // Network optimization: position sync 10x/second kaafi hai (interpolation
        // beech ki movement smooth kar deta hai). Data aur battery dono bachte hain.
        PhotonNetwork.SendRate = 20;
        PhotonNetwork.SerializationRate = 10;
    }

    /// <summary>Game khulte hi Photon server se connect karo.</summary>
    public void ConnectToServer(string playerName)
    {
        PhotonNetwork.NickName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();

        if (PhotonNetwork.IsConnected)
        {
            OnConnectedToServer?.Invoke();
            return;
        }
        PhotonNetwork.ConnectUsingSettings(); // AppId PhotonServerSettings asset se aata hai
    }

    public override void OnConnectedToMaster()
    {
        Debug.Log("[RoomManager] Photon server se connect ho gaya.");
        OnConnectedToServer?.Invoke();
    }

    /// <summary>Naya private room banao, 4-letter code ke saath.</summary>
    public void CreateRoom()
    {
        createRetries = 0;
        CreateRoomInternal();
    }

    private void CreateRoomInternal()
    {
        if (!PhotonNetwork.IsConnected)
        {
            OnRoomError?.Invoke("Not connected to server. Check your internet.");
            return;
        }

        CurrentRoomCode = GenerateRoomCode();
        var options = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = false,   // public list me nahi dikhega — sirf code se join
            IsOpen = true,
            PlayerTtl = PlayerTtlMs,
            EmptyRoomTtl = EmptyRoomTtlMs,
            CleanupCacheOnLeave = true
        };
        PhotonNetwork.CreateRoom(CurrentRoomCode, options);
    }

    /// <summary>Dost ke diye hue 4-letter code se room join karo.</summary>
    public void JoinRoom(string code)
    {
        if (!PhotonNetwork.IsConnected)
        {
            OnRoomError?.Invoke("Not connected to server. Check your internet.");
            return;
        }
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length != 4)
        {
            OnRoomError?.Invoke("Code must be 4 characters.");
            return;
        }

        CurrentRoomCode = code.Trim().ToUpperInvariant();
        PhotonNetwork.JoinRoom(CurrentRoomCode);
    }

    public override void OnCreatedRoom()
    {
        Debug.Log($"[RoomManager] Room ban gaya. Code: {CurrentRoomCode}");
        OnRoomCreated?.Invoke(CurrentRoomCode);
    }

    public override void OnJoinedRoom()
    {
        wasInRoom = true;
        reconnectAttempted = false;
        createRetries = 0;
        Debug.Log($"[RoomManager] Room join ho gaya. Players: {PlayerCount}");
        OnJoinedRoomEvent?.Invoke();
        OnPlayerCountChanged?.Invoke();
    }

    public override void OnLeftRoom()
    {
        wasInRoom = false;
        CurrentRoomCode = null;
        PlayerRegistry.Clear();
        OnLeftRoomEvent?.Invoke();
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        // Code takra gaya hoga (bahut rare) — naya code bana kar phir try karo,
        // lekin hadd ke saath, warna server down hone par infinite loop banega.
        createRetries++;
        if (createRetries < MaxCreateRetries)
        {
            Debug.LogWarning($"[RoomManager] Room create fail: {message}. Naya code try karte hain ({createRetries}/{MaxCreateRetries}).");
            CreateRoomInternal();
        }
        else
        {
            Debug.LogWarning($"[RoomManager] Room create baar-baar fail: {message}");
            OnRoomError?.Invoke("Could not create room. Check your internet and try again.");
        }
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogWarning($"[RoomManager] Room join fail: {message}");
        // Return code se sahi wajah batao (galat code vs room full)
        if (returnCode == ErrorCode.GameFull)
            OnRoomError?.Invoke("Room is full.");
        else if (returnCode == ErrorCode.GameClosed)
            OnRoomError?.Invoke("Match already started in this room.");
        else
            OnRoomError?.Invoke("Room not found. Check the code.");
    }

    public override void OnPlayerEnteredRoom(Player newPlayer) => OnPlayerCountChanged?.Invoke();
    public override void OnPlayerLeftRoom(Player otherPlayer) => OnPlayerCountChanged?.Invoke();

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        // Host chala gaya, naya host ban gaya — UI refresh karo
        // (Start button ab naye host ko dikhna chahiye)
        OnPlayerCountChanged?.Invoke();
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning($"[RoomManager] Disconnect: {cause}");

        // Beech match me net kata hai to ek baar khud wapas judne ki koshish karo.
        // PlayerTtl ki wajah se 60 second tak jagah aur score bache rehte hain.
        if (wasInRoom && cause != DisconnectCause.DisconnectByClientLogic && !reconnectAttempted)
        {
            reconnectAttempted = true;
            if (PhotonNetwork.ReconnectAndRejoin())
            {
                OnRoomError?.Invoke("Connection lost. Reconnecting...");
                return;
            }
        }

        wasInRoom = false;
        OnRoomError?.Invoke("Connection lost. Check your internet and try again.");
    }

    /// <summary>Room chhodo (menu par wapas).</summary>
    public void LeaveRoom()
    {
        wasInRoom = false; // khud chhoda hai, auto-reconnect nahi chahiye
        if (PhotonNetwork.InRoom)
            PhotonNetwork.LeaveRoom();
        CurrentRoomCode = null;
    }

    // Code ka buffer pehle se bana hai — har baar naya array nahi
    private static readonly char[] CodeBuffer = new char[4];

    /// <summary>
    /// 4-letter code: confusion wale akshar (0/O, 1/I) nahi use karte,
    /// taaki dost code bol kar bhi sahi bata sake.
    /// </summary>
    private string GenerateRoomCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        for (int i = 0; i < 4; i++)
            CodeBuffer[i] = chars[UnityEngine.Random.Range(0, chars.Length)];
        return new string(CodeBuffer);
    }
}
