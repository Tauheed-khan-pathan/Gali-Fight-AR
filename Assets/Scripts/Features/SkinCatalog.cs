using UnityEngine;

/// <summary>
/// SkinCatalog — gun ke colour skins, coins se unlock (Shop panel).
/// Pehla skin "Weapon Colour" hai: matlab weapon ka apna rang use karo.
/// Baaki skins chunne par gun ka rang skin wala ho jata hai
/// (FeatureHub.ApplyGunColour). Sirf local, koi IAP nahi.
/// </summary>
public static class SkinCatalog
{
    public struct SkinDef
    {
        public string Id;
        public string Name;
        public int Cost;
        public Color Colour;   // pehle skin ke liye ignore hota hai
    }

    public static readonly SkinDef[] Skins =
    {
        new SkinDef { Id = "weapon", Name = "Weapon Colour", Cost = 0,
            Colour = Color.white },
        new SkinDef { Id = "fight_red", Name = "Fight Red", Cost = 200,
            Colour = new Color(0.90f, 0.10f, 0.15f) },
        new SkinDef { Id = "gold", Name = "Champion Gold", Cost = 500,
            Colour = new Color(1.00f, 0.75f, 0.10f) },
        new SkinDef { Id = "violet", Name = "Night Violet", Cost = 350,
            Colour = new Color(0.65f, 0.35f, 1.00f) },
        new SkinDef { Id = "lime", Name = "Toxic Lime", Cost = 250,
            Colour = new Color(0.25f, 0.90f, 0.35f) },
        new SkinDef { Id = "silver", Name = "Silver Storm", Cost = 400,
            Colour = new Color(0.85f, 0.85f, 0.88f) },
    };

    private const string KeySelected = "gf_skin_selected";

    public static int SelectedIndex
    {
        get
        {
            int i = Mathf.Clamp(PlayerPrefs.GetInt(KeySelected, 0), 0, Skins.Length - 1);
            return IsUnlocked(i) ? i : 0;
        }
    }

    public static bool IsUnlocked(int index)
    {
        if (index <= 0) return true;
        return EconomyStore.IsUnlocked("skin_" + Skins[index].Id);
    }

    public static bool TryBuy(int index)
    {
        if (index < 0 || index >= Skins.Length || IsUnlocked(index)) return false;
        if (!EconomyStore.TrySpend(Skins[index].Cost)) return false;
        EconomyStore.Unlock("skin_" + Skins[index].Id);
        return true;
    }

    public static void Select(int index)
    {
        if (index < 0 || index >= Skins.Length || !IsUnlocked(index)) return;
        PlayerPrefs.SetInt(KeySelected, index);
        PlayerPrefs.Save();
    }

    /// <summary>Gun par lagne wala asal rang.</summary>
    public static Color SelectedColour(Color weaponColour)
    {
        int i = SelectedIndex;
        return i == 0 ? weaponColour : Skins[i].Colour;
    }
}
