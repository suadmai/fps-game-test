using UnityEngine;

[DefaultExecutionOrder(-150)]
[RequireComponent(typeof(SpiderTankIK))]
public sealed class SpiderPilot : MonoBehaviour
{
    public FirstPersonController player;
    public SpiderOrbitCamera orbit;
    public StreamContact river;
    public KeyCode interact = KeyCode.E;
    public float boardingDistance = 4;
    public bool Occupied { get; private set; }
    SpiderTankIK rig;
    Rigidbody walker;
    float blockedUntil;

    void Awake()
    {
        rig = GetComponent<SpiderTankIK>();
        walker = player.GetComponent<Rigidbody>();
        orbit.gameObject.SetActive(false);
        rig.SetPilot(this, false);
    }

    bool Nearby()
    {
        Vector3 local = transform.InverseTransformPoint(player.transform.position + Vector3.up);
        var hull = new Bounds(Vector3.zero, new Vector3(10,3,15));
        var head = new Bounds(Vector3.forward*11, new Vector3(5,3,5));
        return Mathf.Min(hull.SqrDistance(local),head.SqrDistance(local)) <= boardingDistance*boardingDistance;
    }

    void Update()
    {
        if (Time.timeScale > 0 && Input.GetKeyDown(interact)) TryToggle();
    }

    public bool TryToggle()
    {
        if (!Occupied)
        {
            if (!Nearby()) return false;
            walker.linearVelocity = Vector3.zero;
            walker.angularVelocity = Vector3.zero;
            player.gameObject.SetActive(false);
            orbit.yaw = transform.eulerAngles.y;
            orbit.gameObject.SetActive(true);
            orbit.Follow(1);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            if (!Landing(out var point))
            {
                blockedUntil = Time.time + 2;
                return false;
            }
            orbit.gameObject.SetActive(false);
            var back = transform.position - point;
            back.y = 0;
            player.transform.SetPositionAndRotation(point, Quaternion.LookRotation(back));
            player.gameObject.SetActive(true);
            walker.position = point;
            walker.rotation = player.transform.rotation;
            walker.linearVelocity = Vector3.zero;
            walker.angularVelocity = Vector3.zero;
            Cursor.lockState = player.lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !player.lockCursor;
        }
        Occupied = !Occupied;
        blockedUntil = 0;
        rig.SetPilot(this, Occupied);
        return true;
    }

    bool Landing(out Vector3 point)
    {
        // Prefer the clear rear hatch, then look around the head and flanks.
        var yaw = Quaternion.Euler(0,transform.eulerAngles.y,0);
        for(int i=0;i<24;i++)
        {
            int slot = i%6;
            float along = (i/6-1.5f)*1.8f;
            var offset = slot switch {
                0 => new Vector3(along,0,-9.5f),
                1 => new Vector3(along,0,-10.7f),
                2 => new Vector3(along,0,16),
                3 => new Vector3(along,0,15.2f),
                _ => new Vector3(slot==4 ? -7.5f : 7.5f,0,along)
            };
            var from = transform.position + yaw * offset + Vector3.up*9;
            if (!Physics.Raycast(from, Vector3.down, out var hit, 35, ~0, QueryTriggerInteraction.Ignore)
                || hit.transform.IsChildOf(transform) || hit.normal.y < .78f
                || !(hit.collider is TerrainCollider) || (river && river.InWater(hit.point))) continue;
            point = hit.point + Vector3.up*.18f;
            if (!Physics.CheckCapsule(point+Vector3.up*.52f,point+Vector3.up*1.5f,.52f,~0,QueryTriggerInteraction.Ignore))
                return true;
        }
        point = default;
        return false;
    }

    void OnGUI()
    {
        if (!Occupied && !Nearby()) return;
        string message = Time.time < blockedUntil ? "No clear exit. Move closer to dry ground."
            : Occupied ? $"[{interact}]  Exit tank" : $"[{interact}]  Pilot spider tank";
        GUI.Box(new Rect(Screen.width/2f-160, Screen.height*.78f,320,28),message);
    }
}
