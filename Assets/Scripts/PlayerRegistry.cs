using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// PlayerRegistry — saare players ki tez lookup table.
///
/// PERFORMANCE TECHNIQUE (DSA):
/// - Dictionary&lt;int, PlayerHealth&gt; : actor number se player dhundhna O(1)
///   hai. List me dhundhna O(n) hota — 6 player me farq chhota hai, lekin
///   goli har 0.25 second me chalti hai aur ye aadat sahi hai.
/// - Dictionary&lt;Collider, PlayerHealth&gt; : raycast hitbox se seedha
///   PlayerHealth mil jata hai, GetComponentInParent ki tree-walk nahi karni
///   padti. Component search gameplay loop ki mehngi cheezon me se hai.
/// - Static class hai, MonoBehaviour nahi: scene me rakhna nahi padta,
///   Update/Awake ka kharcha zero, kahin se bhi access ho jata hai.
/// - Dictionary ki capacity pehle se di hai (8) taaki andar ka array
///   baar-baar bada na ho (rehash = allocation).
///
/// PlayerHealth khud ko Start me Register aur OnDestroy me Unregister karta hai.
/// </summary>
public static class PlayerRegistry
{
    private static readonly Dictionary<int, PlayerHealth> ByActor =
        new Dictionary<int, PlayerHealth>(8);

    private static readonly Dictionary<Collider, PlayerHealth> ByHitbox =
        new Dictionary<Collider, PlayerHealth>(8);

    /// <summary>Apna player (HUD bandhne ke liye).</summary>
    public static PlayerHealth Local { get; private set; }

    public static int Count => ByActor.Count;

    public static void Register(PlayerHealth health)
    {
        if (health == null || health.photonView.Owner == null) return;

        ByActor[health.photonView.Owner.ActorNumber] = health;

        if (health.photonView.IsMine)
            Local = health;

        Collider[] hitboxes = health.HitboxColliders;
        if (hitboxes != null)
        {
            for (int i = 0; i < hitboxes.Length; i++)
            {
                if (hitboxes[i] != null)
                    ByHitbox[hitboxes[i]] = health;
            }
        }
    }

    public static void Unregister(PlayerHealth health)
    {
        if (health == null) return;

        if (health.photonView.Owner != null)
        {
            int actor = health.photonView.Owner.ActorNumber;
            // Sirf tab hatao jab table me wahi instance ho
            if (ByActor.TryGetValue(actor, out PlayerHealth current) && current == health)
                ByActor.Remove(actor);
        }

        if (Local == health)
            Local = null;

        Collider[] hitboxes = health.HitboxColliders;
        if (hitboxes != null)
        {
            for (int i = 0; i < hitboxes.Length; i++)
            {
                if (hitboxes[i] != null &&
                    ByHitbox.TryGetValue(hitboxes[i], out PlayerHealth current) &&
                    current == health)
                {
                    ByHitbox.Remove(hitboxes[i]);
                }
            }
        }
    }

    /// <summary>Actor number se player — O(1).</summary>
    public static bool TryGetByActor(int actorNumber, out PlayerHealth health)
    {
        return ByActor.TryGetValue(actorNumber, out health);
    }

    /// <summary>Raycast jis hitbox par laga, uska player — O(1).</summary>
    public static bool TryGetByHitbox(Collider hitbox, out PlayerHealth health)
    {
        return ByHitbox.TryGetValue(hitbox, out health);
    }

    /// <summary>Room chhodne par sab saaf karo (purane reference na bachein).</summary>
    public static void Clear()
    {
        ByActor.Clear();
        ByHitbox.Clear();
        Local = null;
    }
}
