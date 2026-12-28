using UnityEngine;

/// <summary>
/// GameBootstrap — Assets/Scenes/Game.unity (bootstrap scene) me rakha hai.
/// Editor me project khulte hi AutoSceneSetup is placeholder scene ko
/// SceneBuilder se poori asal game scene me badal deta hai. Agar kisi
/// wajah se wo na ho paye aur ye placeholder Play ho jaye, to khaali
/// screen ke bajaye wajah Console me saaf dikhegi.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    private void Awake()
    {
        Debug.LogWarning(
            "[Gali Fight] Ye bootstrap placeholder scene hai. " +
            "Unity Editor me upar menu se 'Gali Fight > Build Game Scene' " +
            "chalao, phir Game.unity double-click karke Play karo.");
    }
}
