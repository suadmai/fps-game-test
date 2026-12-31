using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class Aiming : MonoBehaviour
{
    public float speed;
    public float returnSpeed;
    public Vector3 aimPos;
    public Vector3 normalPos;
    public Quaternion initialRotation;
    public Quaternion aimRotation;
    public Transform sight;
    [Header("Weapon movement")]
    [SerializeField] float walkBob = 0.012f;
    [SerializeField] float jumpLift = 0.035f;
    [SerializeField] float landingDip = 0.055f;

    public enum SwingCurve { Snappy, Linear, Smooth, Classic, Custom }

    [Header("Camera swing")]
    [SerializeField] SwingCurve swingCurve = SwingCurve.Snappy;
    [Tooltip("Custom only. X is normalized turn speed, Y is swing strength.")]
    [SerializeField] AnimationCurve customResponse = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    [SerializeField, Range(0, 10)] float muzzleLead = 5f;
    [SerializeField, Range(0, 8)] float cameraRoll = 3.2f;
    [SerializeField, Min(1)] float fullTurnRate = 270f;
    [Tooltip("Milliseconds of silence on each mouse axis before the barrel returns to center.")]
    [SerializeField, Range(0f, 100f)] float stopDelayMs = 35f;
    [Tooltip("Higher values center the muzzle faster after Stop Delay. At 16, 95% of the swing fades in 0.19 seconds.")]
    [SerializeField, Range(2f, 50f)] float swayReturnSpeed = 16f;
    Vector2 turn, quiet;

    // A missed sample on one axis should not cancel a continuing turn on that axis.
    static float TrackAxis(float current, float target, ref float quietTime, float dt, float hold, bool classic, float returnRate)
    {
        if (target == 0f)
        {
            float remaining = System.Math.Max(0f, hold - quietTime);
            quietTime += dt;
            if (dt <= remaining) return current;
            dt -= remaining;
            float eased = current * (float)System.Math.Exp(-returnRate * dt);
            return System.Math.Abs(eased) < 0.001f ? 0f : eased;
        }

        quietTime = 0f;
        if (target * current < 0f) return target;
        bool rising = System.Math.Abs(target) >= System.Math.Abs(current);
        if (rising) return target;
        // Follow sustained slowdowns without snapping back on a weaker sample.
        float response = classic ? 32f : 18f;
        return target + (current - target) * (float)System.Math.Exp(-response * dt);
    }

    [Header("Weapon inspection")]
    [SerializeField] KeyCode inspectKey = KeyCode.Y;
    [SerializeField, Range(0.5f, 20f)] float inspectSensitivity = 5f;
    [SerializeField, Range(0.6f, 2f)] float inspectDistance = 1f;
    [SerializeField] Vector3 inspectAngles = new Vector3(-8f, -68f, 10f);
    bool inspecting, waitForMouseUp, exitPressed;
    float inspectWeight, inspectYaw, inspectPitch;
    Vector3 inspectPivot, inspectCenter;
    public bool BlocksWeaponInput => InInspection || waitForMouseUp;
    public bool InInspection => inspecting || inspectWeight > 0f || exitPressed;

    void FrameWeapon()
    {
        Bounds bounds = default;
        bool found = false;
        foreach (Renderer mesh in GetComponentsInChildren<Renderer>())
        {
            if (!mesh.enabled || !(mesh is MeshRenderer || mesh is SkinnedMeshRenderer)) continue;
            Bounds local = mesh.localBounds;
            Matrix4x4 matrix = transform.worldToLocalMatrix * mesh.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3((i & 1) == 0 ? local.min.x : local.max.x,
                    (i & 2) == 0 ? local.min.y : local.max.y, (i & 4) == 0 ? local.min.z : local.max.z);
                Vector3 point = matrix.MultiplyPoint3x4(corner);
                if (!found) bounds = new Bounds(point, Vector3.zero);
                else bounds.Encapsulate(point);
                found = true;
            }
        }
        inspectPivot = Vector3.Scale(bounds.center, transform.localScale);
        float radius = Vector3.Scale(bounds.extents, transform.localScale).magnitude;
        float depth = Mathf.Max(0.32f, radius * 1.75f * inspectDistance, radius + 0.06f);
        inspectCenter = new Vector3(0f, -0.035f * depth, depth);
    }

    void ReadInspection(float dt)
    {
        exitPressed = false;
        if (!player || dt <= 0f) return;
        bool mouseHeld = Input.GetMouseButton(0) || Input.GetMouseButton(1);
        if (!mouseHeld) waitForMouseUp = false;
        if (inspecting)
        {
            if (Input.anyKeyDown || Input.mouseScrollDelta.y != 0f)
            {
                exitPressed = true;
                inspecting = false;
                waitForMouseUp = mouseHeld;
            }
            else
            {
                inspectYaw = (inspectYaw + Input.GetAxisRaw("Mouse X") * inspectSensitivity) % 360f;
                inspectPitch = (inspectPitch - Input.GetAxisRaw("Mouse Y") * inspectSensitivity) % 360f;
            }
        }
        else if (inspectWeight == 0f && Input.GetKeyDown(inspectKey))
        {
            inspecting = true;
            inspectYaw = inspectPitch = 0f;
            FrameWeapon();
        }

        if (InInspection && mouseHeld) waitForMouseUp = true;
        inspectWeight = Mathf.MoveTowards(inspectWeight, inspecting ? 1f : 0f, dt / (inspecting ? 0.25f : 0.16f));
        player.InspectingWeapon = InInspection;
    }

    void PoseInspection()
    {
        float t = Mathf.SmoothStep(0f, 1f, inspectWeight);
        Quaternion rotation = Quaternion.AngleAxis(inspectPitch, Vector3.right)
            * Quaternion.AngleAxis(inspectYaw, Vector3.up) * Quaternion.Euler(inspectAngles);
        Quaternion pose = Quaternion.Slerp(transform.localRotation, rotation, t);
        Vector3 center = transform.localPosition + transform.localRotation * inspectPivot;
        Vector3 path = Vector3.Lerp(center, inspectCenter, t);
        path.y += 0.035f * Mathf.Sin(t * Mathf.PI);
        transform.SetLocalPositionAndRotation(path - pose * inspectPivot, pose);
    }

    Rigidbody body;
    FirstPersonController player;
    WeaponController weaponController;
    Vector3 basePosition;
    Quaternion baseRotation;
    float landing, phase, stride, lift, impact, fallSpeed, airTime, hipWeight;
    bool airborne;

    void Start()
    {
        aimRotation = baseRotation = transform.localRotation;
        normalPos = basePosition = transform.localPosition;
        // Some holders have no saved rest rotation.
        if (Quaternion.Dot(initialRotation, initialRotation) < 0.0001f)
            initialRotation = baseRotation;

        player = GetComponentInParent<FirstPersonController>();
        weaponController = GetComponentInChildren<WeaponController>(true);
        if (!weaponController) weaponController = GetComponentInParent<WeaponController>();
        if (player) body = player.GetComponent<Rigidbody>();
        if (body)
        {
            // Some models also carry a second mouse sway on the gun itself.
            foreach (var sway in GetComponentsInChildren<Sway>(true))
                sway.enabled = false;
        }
    }

    void OnDisable()
    {
        if (player && InInspection) player.InspectingWeapon = false;
        inspecting = waitForMouseUp = exitPressed = false;
        inspectWeight = 0f;
        if (!body) return;
        transform.SetLocalPositionAndRotation(basePosition, baseRotation);
        turn = quiet = Vector2.zero;
        landing = phase = stride = lift = impact = fallSpeed = airTime = hipWeight = 0f;
        airborne = false;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        ReadInspection(dt);
        bool aiming = !BlocksWeaponInput && Input.GetMouseButton(1) && sight;
        // Keep the sight interpolation independent of the additive movement.
        basePosition = Vector3.Lerp(basePosition, aiming ? -sight.localPosition : normalPos,
            (aiming ? speed : returnSpeed) * dt);
        baseRotation = Quaternion.Slerp(baseRotation, aiming ? Quaternion.identity : initialRotation, speed * dt);
        transform.SetLocalPositionAndRotation(basePosition, baseRotation);
        if (!body || dt <= 0f) return;

        Vector3 v = body.linearVelocity;
        float pace = Mathf.Clamp(new Vector2(v.x, v.z).magnitude / Mathf.Max(player.walkSpeed, 0.1f), 0f, 1.45f);
        // Detect takeoff and touchdown from physical motion, including walking off ledges.
        if (Mathf.Abs(v.y) > 0.55f)
        {
            airborne = true;
            airTime += dt;
            fallSpeed = Mathf.Max(fallSpeed, -v.y);
        }
        else if (airborne && fallSpeed > 0f)
        {
            if (airTime > 0.09f) impact = Mathf.Clamp01(fallSpeed / 7f);
            airborne = false;
            fallSpeed = airTime = 0f;
        }

        float blend = 1f - Mathf.Exp(-14f * dt);
        hipWeight = Mathf.MoveTowards(hipWeight, aiming ? 0f : 1f, dt * 10f);
        bool suppressRunningBob = player.GetSprint() && weaponController && !weaponController.runningBob;
        stride = Mathf.Lerp(stride, airborne || suppressRunningBob ? 0f : pace, blend);
        phase = (phase + stride * 6.6f * dt) % (2f * Mathf.PI);
        float side = Mathf.Sin(phase) * stride;
        float step = Mathf.Sin(2f * phase) * stride;
        lift = Mathf.Lerp(lift, airborne ? Mathf.Clamp(v.y / 6f, -0.55f, 1f) : 0f, blend);

        landing = Mathf.Lerp(landing, impact, 1f - Mathf.Exp(-32f * dt));
        Vector3 offset = new Vector3(side * walkBob, step * walkBob * 0.65f
            + lift * jumpLift - landing * landingDip, -Mathf.Abs(lift) * 0.02f);
        Vector3 angles = new Vector3(-lift * 5f + landing * 6f + step * 0.45f, side * 0.6f, -side * 1.3f);
        transform.SetLocalPositionAndRotation(basePosition + offset * hipWeight,
            baseRotation * Quaternion.Euler(angles * hipWeight));
        impact *= Mathf.Exp(-13f * dt);
    }

    // Weapon.Update reads the unswung muzzle. The next early Update rebuilds
    // the holder pose before firing, so this visual offset never accumulates.
    void LateUpdate()
    {
        if (InInspection)
        {
            turn = quiet = Vector2.zero;
            PoseInspection();
            return;
        }
        if (!body || Time.deltaTime <= 0f || hipWeight <= 0f)
        {
            turn = quiet = Vector2.zero;
            return;
        }

        float dt = Time.unscaledDeltaTime;
        Vector2 input = player.cameraCanMove
            ? new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"))
            : Vector2.zero;
        if (player.invertCamera) input.y = -input.y;
        Vector2 rate = input * (player.mouseSensitivity / Mathf.Max(dt * fullTurnRate, 0.001f));
        float magnitude = rate.magnitude;
        float t = Mathf.Clamp01(magnitude);
        float amount;
        switch (swingCurve)
        {
            case SwingCurve.Linear: amount = t; break;
            case SwingCurve.Smooth: amount = Mathf.SmoothStep(0f, 1f, t); break;
            case SwingCurve.Classic: amount = magnitude / Mathf.Sqrt(1f + magnitude * magnitude); break;
            case SwingCurve.Custom: amount = Mathf.Clamp01(customResponse.Evaluate(t)); break;
            default: amount = t * (2f - t); break; // Quadratic ease-out
        }

        Vector2 target = rate.normalized * amount;
        float hold = stopDelayMs * 0.001f;
        bool classic = swingCurve == SwingCurve.Classic;
        turn.x = TrackAxis(turn.x, target.x, ref quiet.x, dt, hold, classic, swayReturnSpeed);
        turn.y = TrackAxis(turn.y, target.y, ref quiet.y, dt, hold, classic, swayReturnSpeed);
        if (turn.sqrMagnitude > 1f) turn.Normalize();
        Vector2 swing = turn * hipWeight;
        if (swing.sqrMagnitude < 0.000001f) return;

        // Holders are direct children of Player Camera. Roll the entire
        // grip around its optical axis, then point the barrel into the turn.
        Quaternion bank = Quaternion.AngleAxis(cameraRoll * swing.x, Vector3.forward);
        Quaternion lead = Quaternion.Euler(-swing.y * muzzleLead * 0.8f, swing.x * muzzleLead, 0f);
        transform.SetLocalPositionAndRotation(bank * transform.localPosition,
            lead * bank * transform.localRotation);
    }
}