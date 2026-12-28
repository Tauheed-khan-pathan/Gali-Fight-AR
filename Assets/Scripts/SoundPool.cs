using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// SoundPool — goli, hit, reload jaisi awaazon ke liye.
///
/// PERFORMANCE TECHNIQUE:
/// - Queue&lt;AudioSource&gt; ko ring buffer ki tarah istemaal karte hain:
///   Dequeue karke awaaz bajao, phir Enqueue karke peeche laga do. Dono O(1).
/// - AudioSource.PlayOneShot ek hi source par theek hai, lekin alag-alag
///   jagah ki awaaz (dost ki goli left se aayi ya right se) ke liye har
///   awaaz ko apni position chahiye — isliye sources ka pool hai.
/// - AudioClipAtPoint jaisi cheez KABHI istemaal nahi karni: wo har baar
///   naya GameObject banata aur Destroy karta hai (allocation + GC spike).
/// - Agar saari sources busy hon to sabse purani awaaz kat jayegi (steal).
///   Laser-tag me ye theek hai — nayi goli ki awaaz purani se zyada zaroori hai.
/// </summary>
public class SoundPool : MonoBehaviour
{
    [Header("Pool settings")]
    [SerializeField] private int sourceCount = 8;    // ek saath kitni awaazein baj sakti hain

    [Header("Shared clips (SceneBuilder gun wale hi clips deta hai)")]
    [SerializeField] private AudioClip shootClip;
    [SerializeField] private AudioClip reloadClip;
    [SerializeField] private AudioClip emptyClip;

    // GameSounds inhi clips ko pitch badal kar hit/kill/UI ke liye
    // istemaal karta hai, jab tak asli clips na banein.
    public AudioClip ShootClip => shootClip;
    public AudioClip ReloadClip => reloadClip;
    public AudioClip EmptyClip => emptyClip;

    private readonly Queue<AudioSource> sources = new Queue<AudioSource>();

    private void Awake()
    {
        for (int i = 0; i < sourceCount; i++)
        {
            var go = new GameObject("PooledAudioSource");
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f; // 3D awaaz — dost kis taraf hai, pata chalega
            sources.Enqueue(source);
        }
    }

    /// <summary>Kisi jagah par awaaz bajao (dost ki goli, hit effect waghera).</summary>
    public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || sources.Count == 0) return;

        AudioSource source = sources.Dequeue();   // sabse purani/free source
        source.spatialBlend = 1f;                 // 3D (Play2D ke baad bhi sahi)
        source.transform.position = position;
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch;
        source.Play();
        sources.Enqueue(source);                  // ring buffer: peeche laga do
    }

    /// <summary>Apni awaaz (HUD/UI) — position matter nahi karti.</summary>
    public void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || sources.Count == 0) return;

        AudioSource source = sources.Dequeue();
        source.spatialBlend = 0f;
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch;
        source.Play();
        // spatialBlend yahin wapas 1 mat karo — bajti awaaz 3D ho jayegi.
        // PlayAt apne istemaal par khud 1 set kar deta hai.
        sources.Enqueue(source);
    }
}
