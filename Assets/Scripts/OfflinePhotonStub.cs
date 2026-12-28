// OfflinePhotonStub.cs — Photon PUN 2 ka OFFLINE badal (stub), sirf pehle
// build/test ke liye.
//
// KYUN HAI YE FILE:
// Asli Photon PUN 2 Unity Asset Store se import hota hai — wo package
// repo me daalna / cloud build me khud download karwana mumkin nahi.
// Bina uske game code compile hi nahi hota tha (Photon.Pun error), matlab
// pehla cloud APK bhi nahi banta.
//
// Ye file Photon ke unhi hisson ki nakal hai jo hamara code istemaal
// karta hai, lekin sab kuch PHONE KE ANDAR hi hota hai:
// - Connect = turant "connected" (koi server nahi)
// - Create/Join Room = akela local room, 1 player (tum khud, master)
// - RPC = apne hi phone par method chal jata hai
// - PhotonNetwork.Instantiate = Resources se prefab local spawn
// Isse menu, AR camera, gun, room code, player spawn — sab pehle APK me
// test ho jayega. Do phone wala asli multiplayer isse NAHI chalega.
//
// ⚠️ ASLI PHOTON IMPORT KARTE WAQT:
// Pehle is file ko DELETE karo (ya Player Settings > Scripting Define
// Symbols me GALI_REAL_PHOTON jod do), warna asli Photon ke saath
// duplicate type error aayega. Uske baad Photon AppId daalna hai
// (docs/UNITY-SETUP.md Step 4-5).
#if !GALI_REAL_PHOTON

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ExitGames.Client.Photon
{
    /// <summary>Photon Hashtable ki nakal — sirf dictionary jaisa kaam.</summary>
    public class Hashtable : Dictionary<object, object>
    {
    }
}

namespace Photon.Realtime
{
    /// <summary>Ek player (offline me sirf tum khud).</summary>
    public class Player
    {
        public int ActorNumber { get; internal set; }
        public string NickName { get; set; }
        public bool IsLocal { get; internal set; }
        public bool IsMasterClient { get; internal set; }

        public ExitGames.Client.Photon.Hashtable CustomProperties { get; } =
            new ExitGames.Client.Photon.Hashtable();

        public void SetCustomProperties(ExitGames.Client.Photon.Hashtable props)
        {
            if (props == null) return;
            foreach (KeyValuePair<object, object> pair in props)
                CustomProperties[pair.Key] = pair.Value;
            Pun.PhotonNetwork.NotifyPlayerPropertiesUpdate(this, props);
        }
    }

    /// <summary>Room ki jaankari (offline me 1 player wala local room).</summary>
    public class Room
    {
        public string Name { get; internal set; }
        public Dictionary<int, Player> Players { get; } =
            new Dictionary<int, Player>();
        public int PlayerCount => Players.Count;
        public byte MaxPlayers { get; internal set; }
        public bool IsOpen { get; set; } = true;
        public bool IsVisible { get; set; } = true;
    }

    public class RoomOptions
    {
        public byte MaxPlayers;
        public bool IsVisible = true;
        public bool IsOpen = true;
        public int PlayerTtl;
        public int EmptyRoomTtl;
        public bool CleanupCacheOnLeave = true;
    }

    public enum DisconnectCause
    {
        None,
        DisconnectByClientLogic,
        DisconnectByServerLogic,
        DisconnectByServerReasonUnknown,
        Exception,
        ExceptionOnConnect,
        TimeoutDisconnect,
        InvalidAuthentication,
        CustomAuthenticationFailed,
        AuthenticationTicketExpired,
        MaxCcuReached,
        InvalidRegion,
        OperationNotAllowedInCurrentState,
        DisconnectByOperationLimit,
        DisconnectByDisconnectMessage
    }

    /// <summary>Asli Photon ke error code (RoomManager inhe check karta hai).</summary>
    public static class ErrorCode
    {
        public const short GameClosed = 32764;
        public const short GameFull = 32765;
        public const short GameDoesNotExist = 32758;
    }
}

namespace Photon.Pun
{
    using Photon.Realtime;

    public enum RpcTarget
    {
        All,
        Others,
        MasterClient,
        AllBuffered,
        OthersBuffered,
        AllViaServer,
        AllBufferedViaServer
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class PunRPC : Attribute
    {
    }

    /// <summary>
    /// PhotonView ki nakal. RPC apne hi phone par chalta hai:
    /// All / apne ko bheja RPC chalega, Others wala offline me kisi ko
    /// nahi jayega (doosra player hai hi nahi).
    /// </summary>
    public class PhotonView : MonoBehaviour
    {
        public int ViewID;
        public List<Component> ObservedComponents = new List<Component>();

        private Player owner;
        public Player Owner
        {
            get => owner ?? PhotonNetwork.LocalPlayer;
            internal set => owner = value;
        }

        public bool IsMine => Owner != null && Owner.IsLocal;

        // RPC method ek baar dhoondh kar cache — har RPC par reflection
        // search nahi hoga
        private readonly Dictionary<string, MethodInfo> rpcCache =
            new Dictionary<string, MethodInfo>();

        public void RPC(string methodName, RpcTarget target, params object[] parameters)
        {
            // Offline me "doosre players" hain hi nahi
            if (target == RpcTarget.Others || target == RpcTarget.OthersBuffered)
                return;
            InvokeLocal(methodName, parameters);
        }

        public void RPC(string methodName, Player targetPlayer, params object[] parameters)
        {
            if (targetPlayer != null && !targetPlayer.IsLocal) return;
            InvokeLocal(methodName, parameters);
        }

        private void InvokeLocal(string methodName, object[] parameters)
        {
            if (!rpcCache.TryGetValue(methodName, out MethodInfo method))
            {
                method = FindRpcMethod(methodName);
                rpcCache[methodName] = method;
            }
            if (method == null)
            {
                Debug.LogWarning("[OfflinePhoton] RPC method nahi mila: " + methodName);
                return;
            }
            // Method jis component par hai, usi par chalao
            Component host = null;
            foreach (Component component in GetComponents<Component>())
            {
                if (component != null && method.DeclaringType != null &&
                    method.DeclaringType.IsInstanceOfType(component))
                {
                    host = component;
                    break;
                }
            }
            if (host != null)
                method.Invoke(host, parameters);
        }

        private MethodInfo FindRpcMethod(string methodName)
        {
            foreach (Component component in GetComponents<Component>())
            {
                if (component == null) continue;
                MethodInfo method = component.GetType().GetMethod(
                    methodName,
                    BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic);
                if (method != null) return method;
            }
            return null;
        }
    }

    /// <summary>Position sync ki nakal — offline me kuch sync nahi hota.</summary>
    public class PhotonTransformView : MonoBehaviour
    {
        public bool m_SynchronizePosition = true;
        public bool m_SynchronizeRotation = true;
        public bool m_SynchronizeScale;
    }

    public class MonoBehaviourPun : MonoBehaviour
    {
        private PhotonView cachedView;

        public PhotonView photonView
        {
            get
            {
                if (cachedView == null)
                    cachedView = GetComponent<PhotonView>();
                return cachedView;
            }
        }
    }

    /// <summary>
    /// Photon callbacks ki nakal. OnEnable me khud ko register karta hai,
    /// PhotonNetwork offline events inhi ko bhejta hai.
    /// </summary>
    public class MonoBehaviourPunCallbacks : MonoBehaviourPun
    {
        public virtual void OnEnable() => PhotonNetwork.RegisterCallback(this);
        public virtual void OnDisable() => PhotonNetwork.UnregisterCallback(this);

        public virtual void OnConnectedToMaster() { }
        public virtual void OnCreatedRoom() { }
        public virtual void OnJoinedRoom() { }
        public virtual void OnLeftRoom() { }
        public virtual void OnCreateRoomFailed(short returnCode, string message) { }
        public virtual void OnJoinRoomFailed(short returnCode, string message) { }
        public virtual void OnPlayerEnteredRoom(Player newPlayer) { }
        public virtual void OnPlayerLeftRoom(Player otherPlayer) { }
        public virtual void OnMasterClientSwitched(Player newMasterClient) { }
        public virtual void OnDisconnected(DisconnectCause cause) { }
        public virtual void OnPlayerPropertiesUpdate(
            Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps) { }
    }

    /// <summary>
    /// PhotonNetwork ki nakal — sab local, koi server nahi.
    /// Create/Join dono akela local room banate hain taaki menu se lekar
    /// player spawn tak poora flow pehle APK me test ho jaye.
    /// </summary>
    public static class PhotonNetwork
    {
        private static readonly List<MonoBehaviourPunCallbacks> Callbacks =
            new List<MonoBehaviourPunCallbacks>();
        private static readonly List<GameObject> NetworkObjects =
            new List<GameObject>();

        public static bool AutomaticallySyncScene { get; set; }
        public static string GameVersion { get; set; }
        public static int SendRate { get; set; }
        public static int SerializationRate { get; set; }

        public static Player LocalPlayer { get; } = new Player
        {
            ActorNumber = 1,
            NickName = "Player",
            IsLocal = true,
            IsMasterClient = true
        };

        public static string NickName
        {
            get => LocalPlayer.NickName;
            set => LocalPlayer.NickName = value;
        }

        public static bool IsConnected { get; private set; }
        public static Room CurrentRoom { get; private set; }
        public static bool InRoom => CurrentRoom != null;
        public static bool IsMasterClient => true; // offline me tum hi host ho

        internal static void RegisterCallback(MonoBehaviourPunCallbacks callback)
        {
            if (!Callbacks.Contains(callback)) Callbacks.Add(callback);
        }

        internal static void UnregisterCallback(MonoBehaviourPunCallbacks callback)
        {
            Callbacks.Remove(callback);
        }

        internal static void NotifyPlayerPropertiesUpdate(
            Player player, ExitGames.Client.Photon.Hashtable changedProps)
        {
            foreach (MonoBehaviourPunCallbacks callback in Snapshot())
                callback.OnPlayerPropertiesUpdate(player, changedProps);
        }

        // Callback ke andar register/unregister ho to list na bigde
        private static MonoBehaviourPunCallbacks[] Snapshot() => Callbacks.ToArray();

        public static bool ConnectUsingSettings()
        {
            if (IsConnected) return true;
            IsConnected = true;
            Debug.Log("[OfflinePhoton] Offline mode — asli Photon abhi import nahi hua. " +
                      "Menu/camera/gun test hoga, do-phone multiplayer nahi.");
            foreach (MonoBehaviourPunCallbacks callback in Snapshot())
                callback.OnConnectedToMaster();
            return true;
        }

        public static bool CreateRoom(string roomName, RoomOptions options)
        {
            EnterLocalRoom(roomName, options);
            foreach (MonoBehaviourPunCallbacks callback in Snapshot())
                callback.OnCreatedRoom();
            foreach (MonoBehaviourPunCallbacks callback in Snapshot())
                callback.OnJoinedRoom();
            return true;
        }

        public static bool JoinRoom(string roomName)
        {
            // Offline me join bhi local room hi banata hai (akela test)
            EnterLocalRoom(roomName, null);
            foreach (MonoBehaviourPunCallbacks callback in Snapshot())
                callback.OnJoinedRoom();
            return true;
        }

        private static void EnterLocalRoom(string roomName, RoomOptions options)
        {
            IsConnected = true;
            CurrentRoom = new Room
            {
                Name = roomName,
                MaxPlayers = options != null ? options.MaxPlayers : (byte)6,
                IsOpen = options == null || options.IsOpen,
                IsVisible = options == null || options.IsVisible
            };
            CurrentRoom.Players[LocalPlayer.ActorNumber] = LocalPlayer;
        }

        public static bool LeaveRoom()
        {
            if (CurrentRoom == null) return false;
            CurrentRoom = null;
            foreach (MonoBehaviourPunCallbacks callback in Snapshot())
                callback.OnLeftRoom();
            // Asli PUN room chhodne par network objects saaf kar deta hai
            foreach (GameObject obj in NetworkObjects)
            {
                if (obj != null) UnityEngine.Object.Destroy(obj);
            }
            NetworkObjects.Clear();
            return true;
        }

        public static bool ReconnectAndRejoin() => false;

        public static GameObject Instantiate(
            string prefabName, Vector3 position, Quaternion rotation)
        {
            GameObject prefab = Resources.Load<GameObject>(prefabName);
            if (prefab == null)
            {
                Debug.LogError("[OfflinePhoton] Resources me prefab nahi mila: " +
                               prefabName);
                return null;
            }
            GameObject instance =
                UnityEngine.Object.Instantiate(prefab, position, rotation);
            PhotonView view = instance.GetComponent<PhotonView>();
            if (view != null)
            {
                view.Owner = LocalPlayer;
                // Asli PUN player views 1000+ se deta hai; scene view (900)
                // se takraav na ho isliye yahan bhi wahi number rakho
                if (view.ViewID == 0) view.ViewID = 1001;
            }
            NetworkObjects.Add(instance);
            return instance;
        }
    }
}

#endif
