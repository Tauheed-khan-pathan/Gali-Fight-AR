using UnityEngine;

/// <summary>
/// PracticeTarget — practice mode ka chhota drone target.
/// FeatureHub spawn karta hai, apni raycast se hit check karta hai.
/// Hit par chhota hota hai / rang badalta hai, kuch hits ke baad
/// "phat" kar nayi jagah par respawn hota hai. Koi network nahi.
/// </summary>
public class PracticeTarget : MonoBehaviour
{
    public int HitsTaken { get; private set; }
    public int HitsToBreak = 3;

    private Vector3 basePosition;
    private float bobPhase;
    private readonly Transform[] rotors = new Transform[4];

    private void Awake()
    {
        basePosition = transform.position;
        bobPhase = Random.Range(0f, 6.28f);
        for (int i = 0; i < 4; i++)
            rotors[i] = transform.Find("Rotor" + i);
    }

    private void Update()
    {
        // Halka upar-neeche + rotor ghumao — asal drone jaisa lage
        Vector3 p = basePosition;
        p.y += Mathf.Sin(Time.time * 2f + bobPhase) * 0.08f;
        transform.position = p;
        for (int i = 0; i < rotors.Length; i++)
            if (rotors[i] != null)
                rotors[i].Rotate(0f,
                    (i % 2 == 0 ? 1440f : -1440f) * Time.deltaTime, 0f);
        // Munh camera ki taraf, shareer seedha (sirf yaw)
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 look = cam.transform.position - p;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Euler(0f,
                    Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0f);
        }
    }

    /// <summary>FeatureHub ki practice ray lagi. Return: target toota kya?</summary>
    public bool RegisterHit()
    {
        HitsTaken++;
        if (HitsTaken >= HitsToBreak)
        {
            HitsTaken = 0;
            RestoreLook();
            return true;
        }
        // Har hit par drone chhota hota hai — progress dikhe
        float scale = 1f - HitsTaken * 0.18f;
        transform.localScale = Vector3.one * Mathf.Max(0.45f, scale);
        return false;
    }

    /// <summary>Nayi jagah par le jao (tootne ke baad FeatureHub call karta hai).</summary>
    public void MoveTo(Vector3 position)
    {
        basePosition = position;
        transform.position = position;
        HitsTaken = 0;
        RestoreLook();
    }

    private void RestoreLook()
    {
        transform.localScale = Vector3.one;
    }
}
