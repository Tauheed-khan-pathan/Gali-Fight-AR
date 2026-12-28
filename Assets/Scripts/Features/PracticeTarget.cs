using UnityEngine;

/// <summary>
/// PracticeTarget — practice mode ka floating target (neon gola).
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
    private Renderer targetRenderer;
    private Color baseColour;

    private void Awake()
    {
        basePosition = transform.position;
        bobPhase = Random.Range(0f, 6.28f);
        targetRenderer = GetComponent<Renderer>();
        if (targetRenderer != null)
            baseColour = targetRenderer.material.color;
    }

    private void Update()
    {
        // Halka upar-neeche — zinda target jaisa lage, kharcha na ke barabar
        Vector3 p = basePosition;
        p.y += Mathf.Sin(Time.time * 2f + bobPhase) * 0.08f;
        transform.position = p;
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
        // Har hit par chhota + laal ki taraf — progress dikhe
        float scale = 0.35f - HitsTaken * 0.07f;
        transform.localScale = Vector3.one * Mathf.Max(0.15f, scale);
        if (targetRenderer != null)
            targetRenderer.material.color =
                Color.Lerp(baseColour, new Color(0.9f, 0.1f, 0.15f), HitsTaken / (float)HitsToBreak);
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
        transform.localScale = Vector3.one * 0.35f;
        if (targetRenderer != null)
            targetRenderer.material.color = baseColour;
    }
}
