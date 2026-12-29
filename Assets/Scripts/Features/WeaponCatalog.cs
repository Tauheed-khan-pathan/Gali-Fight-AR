using UnityEngine;

/// <summary>
/// WeaponCatalog — 5 weapon variants, har ek ke alag damage / fire-rate /
/// magazine / reload / range aur apna colour. Pehla free, baaki coins se
/// unlock (EconomyStore). Selected weapon PlayerPrefs me rehta hai aur
/// spawn par ShootingController.ApplyWeaponStats se lagta hai — damage
/// RPC wahi purana hai, network path bilkul nahi badla.
/// Naam/stats apne hain, kisi competitor se copy nahi.
/// </summary>
public static class WeaponCatalog
{
    public struct WeaponDef
    {
        public string Id;
        public string Name;
        public string Blurb;
        public int Damage;
        public float FireRate;    // shots per second
        public int Magazine;
        public float ReloadTime;  // seconds
        public float Range;       // metres
        public int Cost;          // coins, 0 = free
        public Color Colour;
    }

    public static readonly WeaponDef[] Weapons =
    {
        new WeaponDef
        {
            Id = "striker", Name = "Striker", Blurb = "Balanced starter blaster",
            Damage = 20, FireRate = 4f, Magazine = 12, ReloadTime = 1.5f,
            Range = 30f, Cost = 0, Colour = new Color(0.10f, 0.90f, 1.00f),
        },
        new WeaponDef
        {
            Id = "rapid", Name = "Rapid Viper", Blurb = "Fast fire, light hits",
            Damage = 12, FireRate = 8f, Magazine = 24, ReloadTime = 1.8f,
            Range = 25f, Cost = 300, Colour = new Color(0.25f, 0.90f, 0.35f),
        },
        new WeaponDef
        {
            Id = "heavy", Name = "Heavy Khanjar", Blurb = "Slow, huge damage",
            Damage = 45, FireRate = 1.6f, Magazine = 6, ReloadTime = 2.2f,
            Range = 35f, Cost = 600, Colour = new Color(0.90f, 0.10f, 0.15f),
        },
        new WeaponDef
        {
            Id = "longshot", Name = "Longshot", Blurb = "Long range, big magazine",
            Damage = 30, FireRate = 2.5f, Magazine = 16, ReloadTime = 2.0f,
            Range = 45f, Cost = 1000, Colour = new Color(1.00f, 0.75f, 0.10f),
        },
        new WeaponDef
        {
            Id = "scatter", Name = "Scatter Shaheen", Blurb = "Close range blast, huge hit",
            Damage = 55, FireRate = 1.1f, Magazine = 5, ReloadTime = 2.4f,
            Range = 18f, Cost = 800, Colour = new Color(0.75f, 0.30f, 1.00f),
        },
    };

    private const string KeySelected = "gf_weapon_selected";

    public static int SelectedIndex
    {
        get
        {
            int i = Mathf.Clamp(PlayerPrefs.GetInt(KeySelected, 0), 0, Weapons.Length - 1);
            // Unlock na ho to hamesha starter par wapas (save bigda ho tab bhi safe)
            return IsUnlocked(i) ? i : 0;
        }
    }

    public static WeaponDef Selected => Weapons[SelectedIndex];

    public static bool IsUnlocked(int index)
    {
        if (index <= 0) return true;
        return EconomyStore.IsUnlocked("weapon_" + Weapons[index].Id);
    }

    public static bool TryBuy(int index)
    {
        if (index < 0 || index >= Weapons.Length || IsUnlocked(index)) return false;
        if (!EconomyStore.TrySpend(Weapons[index].Cost)) return false;
        EconomyStore.Unlock("weapon_" + Weapons[index].Id);
        return true;
    }

    public static void Select(int index)
    {
        if (index < 0 || index >= Weapons.Length || !IsUnlocked(index)) return;
        PlayerPrefs.SetInt(KeySelected, index);
        PlayerPrefs.Save();
    }

    /// <summary>Selected weapon ke stats apni gun par lagao.</summary>
    public static void ApplyTo(ShootingController gun)
    {
        if (gun == null) return;
        WeaponDef w = Selected;
        gun.ApplyWeaponStats(w.Damage, w.FireRate, w.Magazine, w.ReloadTime, w.Range);
    }
}
