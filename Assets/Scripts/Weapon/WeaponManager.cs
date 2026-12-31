using System;
using UnityEngine;

// The weapon array is the player's catalog of weapon hierarchies, including inactive ones.
public class WeaponManager : MonoBehaviour
{
    [Serializable]
    public class Kit
    {
        public string name = "Kit";
        public int primary;
        public int secondary = 1;
        [NonSerialized] public KitSnapshot state;
    }

    public GameObject[] weapons;
    public int startingWeapon;
    public Kit[] kits;
    public int startingKit;
    public KeyCode nextKitKey = KeyCode.K;
    public KeyCode pickupKey = KeyCode.E;
    [Min(0.1f)] public float pickupRange = 3f;
    int current = -1;
    int activeKit;
    KitSnapshot equipped;
    bool dropped;

    public WeaponController CurrentWeapon => GetWeapon(current);
    public string CurrentKitName => equipped != null ? equipped.name : "";

    WeaponController GetWeapon(int index) => weapons != null && index >= 0 && index < weapons.Length && weapons[index]
        ? weapons[index].GetComponentInChildren<WeaponController>(true) : null;

    void Start()
    {
        if (weapons == null || weapons.Length == 0) return;
        if (kits == null || kits.Length == 0)
            kits = new[] { new Kit { name = "Default", primary = Mathf.Clamp(startingWeapon, 0, weapons.Length - 1), secondary = weapons.Length > 1 ? (startingWeapon == 1 ? 0 : 1) : -1 } };
        for (int i = 0; i < weapons.Length; i++) if (weapons[i]) weapons[i].SetActive(false);
        activeKit = Mathf.Clamp(startingKit, 0, kits.Length - 1);
        EquipConfiguredKit(activeKit);
    }

    void Update()
    {
        if (equipped == null) return;
        if (CurrentWeapon && CurrentWeapon.BlocksInput) return;
        if (Input.GetKeyDown(pickupKey)) TryPickup();
        if (Input.GetKeyDown(nextKitKey) && kits.Length > 1) SwitchKit((activeKit + 1) % kits.Length);
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectWeapon(equipped.primaryIndex);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectWeapon(equipped.secondaryIndex);
        else if (Input.mouseScrollDelta.y != 0f)
            SelectWeapon(current == equipped.primaryIndex ? equipped.secondaryIndex : equipped.primaryIndex);
    }

    KitSnapshot CreateKit(Kit kit)
    {
        if (kit == null) return null;
        var primary = GetWeapon(kit.primary);
        var secondary = kit.secondary != kit.primary ? GetWeapon(kit.secondary) : null;
        if (!primary || !primary.data) return null;
        return new KitSnapshot { name = kit.name, primaryIndex = kit.primary, secondaryIndex = secondary && secondary.data ? kit.secondary : -1,
            primary = WeaponAmmo.FromDefaults(primary.data), secondary = secondary && secondary.data ? WeaponAmmo.FromDefaults(secondary.data) : null };
    }

    void SaveEquipped()
    {
        if (equipped == null) return;
        var primary = GetWeapon(equipped.primaryIndex);
        var secondary = GetWeapon(equipped.secondaryIndex);
        if (primary) equipped.primary = primary.CaptureAmmo();
        if (secondary) equipped.secondary = secondary.CaptureAmmo();
    }

    void EquipConfiguredKit(int index)
    {
        if (index < 0 || index >= kits.Length || kits[index] == null) return;
        var state = kits[index].state ?? CreateKit(kits[index]);
        if (state == null) { Debug.LogWarning("Kit needs a valid primary weapon.", this); return; }
        kits[index].state = state;
        activeKit = index;
        Equip(state);
    }

    public void SwitchKit(int index)
    {
        if (index < 0 || index >= kits.Length || index == activeKit || kits[index] == null) return;
        var next = kits[index].state ?? CreateKit(kits[index]);
        if (next == null) return;
        SaveEquipped();
        EquipConfiguredKit(index);
    }

    void Equip(KitSnapshot state)
    {
        if (current >= 0 && current < weapons.Length && weapons[current]) weapons[current].SetActive(false);
        current = -1;
        equipped = state;
        GetWeapon(state.primaryIndex).RestoreAmmo(state.primary);
        var secondary = GetWeapon(state.secondaryIndex);
        if (secondary) secondary.RestoreAmmo(state.secondary);
        SelectWeapon(state.primaryIndex);
    }

    public void SelectWeapon(int index)
    {
        if (equipped == null || (index != equipped.primaryIndex && index != equipped.secondaryIndex) || !GetWeapon(index) || index == current) return;
        if (current >= 0 && current < weapons.Length && weapons[current]) weapons[current].SetActive(false);
        current = index;
        weapons[current].SetActive(true);
        CurrentWeapon.RefreshHUD();
    }

    int FindWeapon(WeaponData data)
    {
        if (!data || weapons == null) return -1;
        for (int i = 0; i < weapons.Length; i++) { var weapon = GetWeapon(i); if (weapon && weapon.data == data) return i; }
        return -1;
    }

    void TryPickup()
    {
        KitPickup closest = null;
        float distance = pickupRange * pickupRange;
        foreach (var pickup in FindObjectsByType<KitPickup>(FindObjectsSortMode.None))
        {
            float d = (pickup.transform.position - transform.position).sqrMagnitude;
            if (d <= distance) { closest = pickup; distance = d; }
        }
        if (!closest || closest.snapshot == null) return;
        var incoming = closest.snapshot.Copy();
        incoming.primaryIndex = FindWeapon(incoming.primary.data);
        incoming.secondaryIndex = incoming.secondary != null ? FindWeapon(incoming.secondary.data) : -1;
        if (incoming.primaryIndex < 0 || (incoming.secondary != null && incoming.secondaryIndex < 0))
        {
            Debug.Log("Cannot pick up kit: weapon missing from this player's catalog.", this);
            return;
        }
        SaveEquipped();
        // Exchange the currently equipped kit with the one on the ground.
        closest.snapshot = equipped.Copy();
        kits[activeKit].state = incoming;
        Equip(incoming);
    }

    public void DropKit()
    {
        if (dropped || equipped == null) return;
        dropped = true;
        SaveEquipped();
        KitPickup.Spawn(equipped.Copy(), transform.position + Vector3.up * 0.3f);
    }
}

[Serializable]
public class WeaponAmmo
{
    public WeaponData data;
    public int magazine;
    public int reserve;
    public static WeaponAmmo FromDefaults(WeaponData data) => new WeaponAmmo { data = data, magazine = Mathf.Max(0, data.magazineSize), reserve = Mathf.Max(0, data.startingReserve) };
    public WeaponAmmo Copy() => new WeaponAmmo { data = data, magazine = magazine, reserve = reserve };
}

[Serializable]
public class KitSnapshot
{
    public string name;
    public int primaryIndex;
    public int secondaryIndex;
    public WeaponAmmo primary;
    public WeaponAmmo secondary;
    public KitSnapshot Copy() => new KitSnapshot { name = name, primaryIndex = primaryIndex, secondaryIndex = secondaryIndex, primary = primary?.Copy(), secondary = secondary?.Copy() };
}
