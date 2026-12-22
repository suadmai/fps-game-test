using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-200)]
[RequireComponent(typeof(NavMeshAgent))]
public class MoveToPoint : MonoBehaviour
{
    [SerializeField] Transform pointB;
    [SerializeField] KeyCode commandKey = KeyCode.Q;
    [SerializeField, Range(.12f,.65f)] float holdSeconds = .25f;
    [SerializeField, Range(.1f, 3f)] float wheelSensitivity = 1f;
    [SerializeField] LayerMask terrainMask = Physics.DefaultRaycastLayers;
    [SerializeField] bool moveOnStart = true;
    [SerializeField] Animator companionAnimator;
    static readonly int Speed = Animator.StringToHash("Speed");

    NavMeshAgent agent;
    FirstPersonController player;
    CommandRose rose;
    [Header("Retreat / stay nearby")]
    [Tooltip("Start a catch-up only beyond this distance.")]
    [SerializeField, Min(2f)] float catchUpDistance = 8f;
    [Tooltip("Stop and wait once this close to the player.")]
    [SerializeField, Min(1.2f)] float retreatDistance = 4f;
    bool catchingUp;
    bool following;
    float nextFollowCheck;
    Vector3 lastPlayerPosition;
    Ray aim;
    bool tracking, open, previousLook;
    float pressedAt;
    Vector2 cursor;
    int choice;
    bool Ready => agent && agent.isActiveAndEnabled && agent.isOnNavMesh;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        player = FindAnyObjectByType<FirstPersonController>();

        rose = new CommandRose();
        if (moveOnStart && pointB && Ready) Go(pointB.position);
    }

    void Update()
    {
        if (companionAnimator)
        {
            Vector3 velocity = Ready ? agent.velocity : Vector3.zero;
            velocity.y = 0f;
            companionAnimator.SetFloat(Speed, velocity.magnitude, .1f, Time.deltaTime);
        }
        if (rose == null) return;
        rose.Tick();
        if (following && player && Ready && Time.time >= nextFollowCheck)
            UpdateFollow();
        if (!player || !player.playerCamera || player.InspectingWeapon ||
            Time.timeScale == 0 || Input.GetKeyDown(KeyCode.Escape)) { Cancel(); return; }
        if (Input.GetKeyDown(commandKey))
        {
            tracking = true;
            pressedAt = Time.unscaledTime;
        }
        if (!tracking) return;
        if (!open && Time.unscaledTime - pressedAt >= holdSeconds)
        {
            open = true;
            previousLook = player.cameraCanMove;
            player.cameraCanMove = false;
            aim = SightRay();
            cursor = Vector2.zero;
            choice = -1;
            rose.Show();
        }
        if (open)
        {
            var motion = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            cursor = Vector2.ClampMagnitude(cursor + motion * (.16f * wheelSensitivity), 1f);
            choice = Sector(cursor);
            rose.Highlight(choice,cursor);
        }
    }

    void LateUpdate()
    {
        if (!tracking || Input.GetKey(commandKey)) return;
        int order = open ? choice : 0;
        Ray ray = open ? aim : SightRay();
        Cancel();
        if (order >= 0) Issue(order,ray);
    }

    Ray SightRay() => player.playerCamera.ViewportPointToRay(new Vector3(.5f,.5f,0));

    static int Sector(Vector2 v)
    {
        if (v.sqrMagnitude < .055f) return -1;
        if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) return v.x > 0 ? 1 : 3;
        return v.y > 0 ? 0 : 2;
    }

    void Cancel()
    {
        if (open && player) player.cameraCanMove = previousLook;
        if (open) rose.Hide();
        tracking = open = false;
    }
    void OnDisable() { Cancel(); rose?.Clear(); }
    void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
    void OnDestroy() { rose?.Dispose(); }

    bool Hit(Ray ray, float range, out RaycastHit nearest)
    {
        nearest = default;
        float best = float.PositiveInfinity;
        foreach (var h in Physics.RaycastAll(ray,range,terrainMask,QueryTriggerInteraction.Ignore))
        {
            if (h.distance >= best || h.transform.IsChildOf(transform) ||
                (player && h.transform.IsChildOf(player.transform))) continue;
            nearest = h;
            best = h.distance;
        }
        return best < float.PositiveInfinity;
    }

    void StopAgent()
    {
        agent.ResetPath();
        agent.velocity = Vector3.zero;
    }

    void Issue(int order, Ray ray)
    {
        if ((following || order == 3) && Ready) StopAgent();
        catchingUp = false;
        following = order == 3;
        if (!Ready) { rose.Notify("AGENT OFF NAVMESH"); return; }
        if (order == 2)
        {
            StopAgent();
            Mark(transform.position - Vector3.up * agent.baseOffset);
            rose.Notify("HOLDING POSITION");
            return;
        }
        if (following)
        {
            Mark(transform.position - Vector3.up * agent.baseOffset);
            bool found = UpdateFollow();
            rose.Notify(found ? "STAYING NEARBY" : "WAITING FOR ROUTE");
            return;
        }
        if (!Hit(ray,250f,out var hit)) { rose.Notify("AIM AT A SURFACE"); return; }
        Vector3 target = hit.point + hit.normal * .06f;
        bool ok = order == 0 ? Go(target) : Cover(target);
        rose.Notify(ok ? CommandRose.Labels[order] : order == 1 ? "NO REACHABLE COVER" : "NO ROUTE");
    }

    bool UpdateFollow()
    {
        nextFollowCheck = Time.time + .2f;
        if (!player) return false;

        Vector3 position = player.transform.position;
        Vector3 feet = transform.position - Vector3.up * agent.baseOffset;
        float separation = Vector3.ProjectOnPlane(feet - position, Vector3.up).magnitude;
        float outer = Mathf.Max(catchUpDistance, retreatDistance + .5f);

        // Wait at the current spot. Never back away or circle the player.
        if (!catchingUp && separation <= outer) return true;

        if (catchingUp)
        {
            bool arrived = !agent.pathPending && (!agent.hasPath ||
                agent.remainingDistance <= agent.stoppingDistance + .1f);
            if (separation <= retreatDistance || (arrived && separation <= outer))
            {
                StopAgent();
                catchingUp = false;
                Mark(feet);
                return true;
            }

            // Keep a fixed meeting point unless the player has moved well beyond it.
            float drift = Vector3.ProjectOnPlane(position - lastPlayerPosition, Vector3.up).magnitude;
            if (!arrived && (separation <= outer || drift < outer * .5f)) return true;
        }

        catchingUp = Retreat();
        if (catchingUp) lastPlayerPosition = position;
        else
        {
            StopAgent();
            nextFollowCheck = Time.time + .5f;
        }
        return catchingUp;
    }

    bool Retreat()
    {
        if (!player || !NavMesh.SamplePosition(player.transform.position, out var center, 2f, agent.areaMask))
            return false;

        Vector3 approach = Vector3.ProjectOnPlane(transform.position - center.position, Vector3.up);
        if (approach.sqrMagnitude < .01f) approach = -player.transform.forward;
        float distance = Mathf.Max(1.2f, retreatDistance);
        for (int i = 0; i < 16; i++)
        {
            float angle = ((i + 1) / 2) * (i % 2 == 0 ? -22.5f : 22.5f);
            Vector3 target = center.position + Quaternion.AngleAxis(angle, Vector3.up) * approach.normalized * distance;
            if (!NavMesh.SamplePosition(target, out var spot, .4f, agent.areaMask)) continue;
            Vector3 offset = Vector3.ProjectOnPlane(spot.position - player.transform.position, Vector3.up);
            if (Mathf.Abs(offset.magnitude - distance) > .4f ||
                NavMesh.Raycast(center.position, spot.position, out _, agent.areaMask)) continue;
            if (Go(spot.position)) return true;
        }
        return false;
    }

    bool Go(Vector3 target)
    {
        if (!NavMesh.SamplePosition(target,out var nav,1.4f,agent.areaMask)) return false;
        var path = new NavMeshPath();
        if (!agent.CalculatePath(nav.position,path) || path.status != NavMeshPathStatus.PathComplete ||
            !agent.SetPath(path)) return false;
        Mark(nav.position);
        return true;
    }

    void Mark(Vector3 position)
    {
        if (pointB) pointB.position = position;
    }

    // The aimed location represents the threat. Require solid cover at torso height.
    bool Cover(Vector3 threat)
    {
        Vector3 origin = transform.position - Vector3.up * agent.baseOffset;
        threat.y = Mathf.Max(origin.y + 1.25f,threat.y);
        float shortest = float.PositiveInfinity;
        Vector3 best = default;
        var path = new NavMeshPath();
        for (int i=0; i<96; i++)
        {
            Vector3 sample = origin + Quaternion.Euler(0,i*15f,0) * Vector3.forward * (2f + 2f*(i/24));
            if (!NavMesh.SamplePosition(sample,out var nav,1f,agent.areaMask)) continue;
            Vector3 chest = nav.position + Vector3.up * 1.1f;
            Vector3 toward = threat - chest;
            if (toward.magnitude < 1f || !Hit(new Ray(chest,toward.normalized),
                Mathf.Min(2.5f,toward.magnitude-.03f),out var wall) || Mathf.Abs(wall.normal.y) > .4f) continue;
            if (!agent.CalculatePath(nav.position,path) || path.status != NavMeshPathStatus.PathComplete) continue;
            var corners = path.corners;
            float cost = wall.distance;
            for (int j=1;j<corners.Length;j++) cost += Vector3.Distance(corners[j-1],corners[j]);
            if (cost < shortest) { shortest=cost; best=nav.position; }
        }
        return shortest < float.PositiveInfinity && Go(best);
    }
}
