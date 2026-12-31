using UnityEngine;

[CreateAssetMenu(menuName = "Weapons/Weapon Data")]
public class WeaponData : ScriptableObject
{
    public enum FireMode { FullAuto, SemiAuto, Burst }
    public FireMode initialFireMode = FireMode.FullAuto;
    public bool canCycleFireMode = true;
    [Min(1)] public int burstRounds = 3;
    [Min(0.01f)] public float shotsPerSecond = 10f;
    [Min(1)] public int magazineSize = 30;
    [Min(0)] public int startingReserve = 90;
    [Min(0f)] public float damage = 10f;
    public GameObject projectilePrefab;
    public GameObject impactPrefab;
    [Tooltip("Force applied to the projectile, using Unity's default Force mode.")]
    public float projectileForce = 1000f;
    [Min(0.01f)] public float projectileLifetime = 5f;
    [Tooltip("Relative weapon weight. 1 preserves the baseline motion; heavier weapons bob, dip and settle more.")]
    [Min(0.1f)] public float weight = 1f;
    public Vector3 recoil = new Vector3(-3f, 1f, 1f);
    [Tooltip("Camera kick per shot in degrees: vertical and maximum horizontal deviation.")]
    public Vector2 cameraRecoil = new Vector2(1f, 0.25f);
    public AudioClip fireSound;
}
