using System.Collections;
using TMPro;
using UnityEngine;

public class WeaponController : MonoBehaviour
{
    public WeaponData data;
    [Tooltip("Enable procedural weapon bob while sprinting.")]
    public bool runningBob = false;
    [Min(0f), Tooltip("Seconds of moving sprint input before this weapon enters its sprint animation, if it has a jog state.")]
    public float jogBeforeSprintDuration = 2f;
    public Transform muzzle;
    public Animator animator;
    public AudioSource audioSource;
    public WeaponPresentation presentation;
    public TextMeshProUGUI ammoCounter;
    public KeyCode reloadKey = KeyCode.R;
    public KeyCode cycleModeKey = KeyCode.B;

    public int Ammo { get; private set; }
    public int ReserveAmmo { get; private set; }
    public WeaponData.FireMode Mode { get; private set; }
    public bool BlocksInput => presentation && presentation.BlocksWeaponInput;
    float nextShot;
    Coroutine burst;
    Collider[] ownerColliders;
    FirstPersonController owner;
    bool hasSprintPlaybackParameter;
    bool hasJogParameter;
    public bool SupportsJogAnimation => hasJogParameter;
    static readonly int JogHash = Animator.StringToHash("Jog");
    static readonly int SprintPlaybackHash = Animator.StringToHash("SprintPlayback");

    bool initialized;

    void Awake() { Initialize(); }

    void Initialize()
    {
        if (initialized) return;
        initialized = true;
        if (!presentation) presentation = GetComponentInParent<WeaponPresentation>();
        if (!animator) animator = GetComponent<Animator>();
        if (animator)
            foreach (var parameter in animator.parameters)
            {
                if (parameter.nameHash == SprintPlaybackHash && parameter.type == AnimatorControllerParameterType.Float)
                    hasSprintPlaybackParameter = true;
                else if (parameter.nameHash == JogHash && parameter.type == AnimatorControllerParameterType.Bool)
                    hasJogParameter = true;
            }
        owner = GetComponentInParent<FirstPersonController>();
        if (owner) ownerColliders = owner.GetComponentsInChildren<Collider>(true);
        else
        {
            var root = GetComponentInParent<WeaponManager>();
            ownerColliders = root ? root.GetComponentsInChildren<Collider>(true) : new Collider[0];
        }
        if (!data) { Debug.LogError("Assign weapon data.", this); enabled = false; return; }
        if (presentation) presentation.SetWeight(data.weight);
        Ammo = Mathf.Max(0, data.magazineSize);
        ReserveAmmo = Mathf.Max(0, data.startingReserve);
        Mode = data.initialFireMode;
    }

    public void SetJogAnimation(bool jogging)
    {
        if (animator && hasJogParameter) animator.SetBool(JogHash, jogging);
    }

    public void SetSprintAnimationPlayback(bool playing)
    {
        if (animator && hasSprintPlaybackParameter)
            animator.SetFloat(SprintPlaybackHash, playing ? 1f : 0f);
    }

    public WeaponAmmo CaptureAmmo()
    {
        Initialize();
        return new WeaponAmmo { data = data, magazine = Ammo, reserve = ReserveAmmo };
    }

    public void RestoreAmmo(WeaponAmmo state)
    {
        Initialize();
        if (state == null || state.data != data) return;
        Ammo = Mathf.Clamp(state.magazine, 0, data.magazineSize);
        ReserveAmmo = Mathf.Max(0, state.reserve);
        RefreshHUD();
    }

    void OnEnable() { RefreshHUD(); }
    void OnDisable() { CancelBurst(); }

    void Update()
    {
        if (!data) return;
        if (BlocksInput) { CancelBurst(); return; }
        if (Input.GetKeyDown(cycleModeKey) && data.canCycleFireMode)
        {
            Mode = (WeaponData.FireMode)(((int)Mode + 1) % 3);
            RefreshHUD();
        }
        if (Input.GetKeyDown(reloadKey)) Reload();
        if (Mode == WeaponData.FireMode.FullAuto && Input.GetMouseButton(0)) TryFire();
        else if (Mode == WeaponData.FireMode.SemiAuto && Input.GetMouseButtonDown(0)) TryFire();
        else if (Mode == WeaponData.FireMode.Burst && Input.GetMouseButtonDown(0) && burst == null)
            burst = StartCoroutine(FireBurst());
    }

    IEnumerator FireBurst()
    {
        yield return null;
        for (int i = 0; i < Mathf.Max(1, data.burstRounds); i++)
        {
            while (Time.time < nextShot && !BlocksInput) yield return null;
            if (BlocksInput || !TryFire()) break;
            if (i + 1 < data.burstRounds) yield return new WaitForSeconds(1f / Mathf.Max(0.01f, data.shotsPerSecond));
        }
        burst = null;
    }

    bool TryFire()
    {
        if (Time.time < nextShot || Ammo <= 0 || !muzzle || !data.projectilePrefab) return false;
        var shot = Instantiate(data.projectilePrefab, muzzle.position, muzzle.rotation);
        var body = shot.GetComponent<Rigidbody>();
        if (!body)
        {
            Debug.LogError("Projectile prefab requires a Rigidbody.", data.projectilePrefab);
            Destroy(shot);
            return false;
        }
        var legacy = shot.GetComponent<bullet>();
        if (legacy) legacy.enabled = false;
        var projectile = shot.GetComponent<Projectile>();
        if (!projectile) projectile = shot.AddComponent<Projectile>();
        projectile.Initialize(data.damage, data.impactPrefab, data.projectileLifetime, ownerColliders);
        body.AddForce(muzzle.forward * data.projectileForce);
        Ammo--;
        nextShot = Time.time + 1f / Mathf.Max(0.01f, data.shotsPerSecond);
        if (presentation) presentation.AddRecoil(data.recoil);
        if (owner) owner.AddCameraRecoil(data.cameraRecoil.x, data.cameraRecoil.y);
        if (animator) animator.SetTrigger("Shoot");
        if (audioSource && data.fireSound) audioSource.PlayOneShot(data.fireSound);
        RefreshHUD();
        return true;
    }

    public void Reload()
    {
        if (!data) return;
        CancelBurst();
        int amount = Mathf.Min(Mathf.Max(0, data.magazineSize - Ammo), ReserveAmmo);
        Ammo += amount;
        ReserveAmmo -= amount;
        RefreshHUD();
    }

    void CancelBurst()
    {
        if (burst == null) return;
        StopCoroutine(burst);
        burst = null;
    }

    public void RefreshHUD()
    {
        if (ammoCounter && data) ammoCounter.text = Ammo + "/" + ReserveAmmo + "\n" + Mode;
    }
}
