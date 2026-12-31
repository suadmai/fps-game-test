using System.Collections.Generic;
using UnityEngine;

// Set the heading before the tank reads camera-relative movement, then follow its final pose.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Camera))]
public sealed class SpiderOrbitCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 52f;
    public float pitch = 26f;
    public float yaw;
    public float sensitivity = 3f;
    readonly RaycastHit[] hits = new RaycastHit[64];
    readonly List<Renderer> hidden = new List<Renderer>();
    float elevation;

    void OnEnable() => elevation = pitch;

    void Update()
    {
        if (!target) return;
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxisRaw("Mouse X") * sensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, 9f, 78f);
        }
        distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * 3, 32, 89);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0);
    }

    void LateUpdate()
    {
        if (target) Follow(Time.deltaTime);
    }

    public void Follow(float dt)
    {
        RestoreTrees();
        Vector3 center = target.position - Vector3.up;
        float clear = pitch;
        // Raise the view over hills and walls instead of pushing the camera inside the tank.
        for (; clear < 80; clear += 4)
        {
            Vector3 ray = Quaternion.Euler(clear, yaw, 0) * Vector3.back;
            int count = Physics.SphereCastNonAlloc(center, 1, ray, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < count; i++)
            {
                Transform t = hits[i].transform;
                if (!t.IsChildOf(target) && !t.TryGetComponent<CapsuleCollider>(out _)) blocked = true;
            }
            if (!blocked) break;
        }
        elevation = Mathf.Max(clear, Mathf.Lerp(elevation, clear, 1 - Mathf.Exp(-6 * dt)));
        Quaternion rotation = Quaternion.Euler(elevation, yaw, 0);
        Vector3 back = rotation * Vector3.back;
        transform.SetPositionAndRotation(center + back * distance, rotation);
        int trees = Physics.SphereCastNonAlloc(center, 6, back, hits, distance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < trees; i++)
        {
            if (!(hits[i].collider is CapsuleCollider) || hits[i].transform.IsChildOf(target)) continue;
            foreach (var trunk in hits[i].collider.GetComponentsInChildren<Renderer>())
            {
                if (trunk.forceRenderingOff) continue;
                trunk.forceRenderingOff = true;
                hidden.Add(trunk);
            }
        }
    }

    void RestoreTrees()
    {
        foreach (var tree in hidden) if (tree) tree.forceRenderingOff = false;
        hidden.Clear();
    }

    void OnDisable() => RestoreTrees();
}
