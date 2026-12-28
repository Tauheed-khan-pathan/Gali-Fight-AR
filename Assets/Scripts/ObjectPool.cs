using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ObjectPool — goli ke effect, hit spark, tracer jaisi cheezon ke liye.
///
/// PERFORMANCE TECHNIQUE:
/// - Queue&lt;GameObject&gt; (FIFO) pool: Get/Release dono O(1). Gameplay ke
///   beech Instantiate/Destroy KABHI nahi hota — wo dono mehenga kaam hai
///   (memory allocation + GC) aur wahi lag/spike ki sabse badi wajah banta hai.
/// - Prewarm: match shuru hone se pehle (menu/loading me) saari cheezein
///   bana kar inactive rakh di jaati hain. Khel ke beech sirf SetActive hota hai.
/// - Expiry bhi ek FIFO Queue hai: ek pool ki saari cheezon ki life ek jitni
///   hoti hai, isliye jo pehle nikla wo pehle expire hoga. Update sirf queue
///   ke front ko dekhta hai — O(1) check, poori list scan nahi hoti.
/// - maxSize cap: pool hadd se bada nahi hota, warna 2GB RAM wale phone par
///   memory bhar jayegi. Cap se zyada Release ho to extra Destroy ho jata hai
///   (ye sirf tab hoga jab prewarm se zyada cheezein ek saath zinda hon).
///
/// Istemaal:
///   hitEffectPool.GetForDuration(hitPoint, Quaternion.identity, 0.3f);
/// GetForDuration wali cheez ko khud Release mat karo — time par khud wapas aayegi.
/// </summary>
public class ObjectPool : MonoBehaviour
{
    [Header("Pool settings")]
    [SerializeField] private GameObject prefab;
    [SerializeField] private int prewarmCount = 8;   // pehle se kitni bana kar rakhein
    [SerializeField] private int maxSize = 32;       // pool ki hadd (memory cap)

    // Idle cheezein (inactive, istemaal ke liye tayyar)
    private readonly Queue<GameObject> idle = new Queue<GameObject>();

    // Time par wapas aane wali cheezein, expiry ke order me (FIFO)
    private readonly Queue<ActiveItem> active = new Queue<ActiveItem>();

    private struct ActiveItem
    {
        public GameObject Obj;
        public float ExpireTime;
    }

    private void Awake()
    {
        if (prefab == null)
        {
            Debug.LogWarning("[ObjectPool] Prefab assign nahi hai — pool khaali rahega.");
            return;
        }
        // Prewarm menu/loading ke time par hota hai, gameplay me nahi
        for (int i = 0; i < prewarmCount; i++)
            idle.Enqueue(CreateNew());
    }

    private GameObject CreateNew()
    {
        GameObject obj = Instantiate(prefab, transform);
        obj.SetActive(false);
        return obj;
    }

    /// <summary>Pool se ek cheez lo. Khud Release karna hoga.</summary>
    public GameObject Get(Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;
        GameObject obj = null;

        // Queue se nikalo; agar koi cheez galti se Destroy ho gayi ho to skip karo
        while (idle.Count > 0 && obj == null)
            obj = idle.Dequeue();

        // Pool khaali hai to ek nayi banao (prewarm sahi rakha to ye rare hoga)
        if (obj == null)
            obj = CreateNew();

        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);
        return obj;
    }

    /// <summary>Pool se cheez lo, seconds ke baad khud wapas aa jayegi.</summary>
    public GameObject GetForDuration(Vector3 position, Quaternion rotation, float seconds)
    {
        GameObject obj = Get(position, rotation);
        if (obj != null)
            active.Enqueue(new ActiveItem { Obj = obj, ExpireTime = Time.time + seconds });
        return obj;
    }

    /// <summary>Cheez pool me wapas rakho.</summary>
    public void Release(GameObject obj)
    {
        if (obj == null || !obj.activeSelf) return; // double-release se bacho

        obj.SetActive(false);

        if (idle.Count < maxSize)
            idle.Enqueue(obj);
        else
            Destroy(obj); // cap se zyada hai — memory bachao
    }

    private void Update()
    {
        // Sirf front check karo: FIFO order ki wajah se front sabse purana hai.
        // Ek frame me jitne expire hue, utne hi niklenge — baaki ko haath nahi lagta.
        float now = Time.time;
        while (active.Count > 0 && active.Peek().ExpireTime <= now)
            Release(active.Dequeue().Obj);
    }
}
