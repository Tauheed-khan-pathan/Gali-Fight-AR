using UnityEngine;
using Photon.Pun;

/// <summary>
/// PlayerSpawner — room join hote hi apna Player network par spawn karta
/// hai aur use AR camera (phone) ke saath-saath chalata hai.
///
/// Kyun zaroori hai:
/// - PhotonNetwork.Instantiate("Player", ...) ke bina koi player object
///   banta hi nahi — na hitbox, na gun, na health. Prefab ka naam
///   "Player" aur jagah Assets/Resources/ hona lazmi hai, kyunki PUN
///   network prefab sirf Resources folder se uthata hai.
/// - Spawn ke baad local player har frame camera ki position par rehta
///   hai; PhotonTransformView us position ko doston ke phone tak
///   bhejta hai, taaki unka crosshair asli dost par lage to hit mile.
/// - UIManager.BindLocalPlayer yahin se call hota hai, taaki HUD
///   (health/ammo) apne player se jud jaye.
///
/// Performance: LateUpdate me sirf position/rotation copy hoti hai,
/// koi allocation nahi, koi search nahi (camera ek baar cache).
/// </summary>
public class PlayerSpawner : MonoBehaviourPunCallbacks
{
    [SerializeField] private string playerPrefabName = "Player";
    [Tooltip("Capsule ka center camera se kitna neeche rahe (meter)")]
    [SerializeField] private float bodyCenterBelowCamera = 0.75f;

    private Transform localPlayer;
    private Transform arCameraTransform;

    public override void OnJoinedRoom()
    {
        SpawnLocalPlayer();
    }

    /// <summary>
    /// Match shuru par spawn guarantee (30 Dec 2026 review: HUD/timer/
    /// drone local player ke bina bhi chalte the, gun exist hi nahi
    /// karti thi aur TAG khaali dabta tha). Gun na mile to yahan se
    /// spawn pakka karo.
    /// </summary>
    public void ForceSpawn()
    {
        if (localPlayer == null) SpawnLocalPlayer();
    }

    public override void OnLeftRoom()
    {
        // Room chhodne par PUN apne network objects khud saaf kar deta hai;
        // bas apna reference chhod do taaki dobara join par fresh spawn ho.
        localPlayer = null;
    }

    private void SpawnLocalPlayer()
    {
        if (localPlayer != null) return; // dobara spawn nahi (reconnect par bhi nahi)
        if (!PhotonNetwork.InRoom) return;

        if (arCameraTransform == null && Camera.main != null)
            arCameraTransform = Camera.main.transform;

        Vector3 spawnPos = arCameraTransform != null
            ? BodyPosition(arCameraTransform.position)
            : new Vector3(0f, 0.85f, 0f);
        Quaternion spawnRot = arCameraTransform != null
            ? YawOnly(arCameraTransform.rotation)
            : Quaternion.identity;

        GameObject player = PhotonNetwork.Instantiate(
            playerPrefabName, spawnPos, spawnRot);
        if (player == null)
        {
            Debug.LogError("[PlayerSpawner] Player prefab nahi mila — " +
                           "Assets/Resources/Player.prefab hona chahiye " +
                           "(SceneBuilder menu dobara chalao).");
            return;
        }

        localPlayer = player.transform;

        var gun = player.GetComponent<ShootingController>();
        var health = player.GetComponent<PlayerHealth>();
        if (UIManager.Instance != null && gun != null && health != null)
            UIManager.Instance.BindLocalPlayer(gun, health);
    }

    private void LateUpdate()
    {
        if (localPlayer == null) return;
        if (arCameraTransform == null)
        {
            if (Camera.main == null) return;
            arCameraTransform = Camera.main.transform;
        }

        // Apna hitbox phone ke saath chale — yahi position
        // PhotonTransformView doston ko bhejta hai.
        localPlayer.position = BodyPosition(arCameraTransform.position);
        localPlayer.rotation = YawOnly(arCameraTransform.rotation);
    }

    private Vector3 BodyPosition(Vector3 cameraPos)
    {
        // Capsule ka center aankh (camera) se neeche, taaki hitbox
        // shareer ki jagah par rahe, sirf phone ki jagah par nahi.
        return new Vector3(cameraPos.x,
                           cameraPos.y - bodyCenterBelowCamera,
                           cameraPos.z);
    }

    private static Quaternion YawOnly(Quaternion rotation)
    {
        // Sirf left-right ghumav rakho; phone upar-neeche jhukane se
        // hitbox letna nahi chahiye.
        Vector3 forward = rotation * Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) return Quaternion.identity;
        return Quaternion.LookRotation(forward.normalized, Vector3.up);
    }
}
