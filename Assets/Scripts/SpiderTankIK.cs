using UnityEngine;

[ExecuteAlways]
public class SpiderTankIK : MonoBehaviour
{
    [System.Serializable]
    public class Leg
    {
        public Transform hip, knee, ankle, tip;
        public Vector3 rest;
        [System.NonSerialized] public Vector3 foot, start, goal, support;
        [System.NonSerialized] public float apex;
    }

    public Leg[] legs;
    public LayerMask ground = ~0;
    [Min(.1f)] public float stride = 2;
    [Min(.01f)] public float duration = .28f;
    [Min(0)] public float lift = 1.4f;
    [Header("Play Mode controls")]
    [Min(0)] public float moveSpeed = 2.8f;
    [Range(0, 60)] public float turnSpeed = 32f;
    [Header("Suspension")]
    [Min(2)] public float rideHeight = 7.28f;
    [Range(0, 30)] public float maxTilt = 21;
    [Min(1)] public float response = 6;
    readonly RaycastHit[] hits = new RaycastHit[64];
    readonly Collider[] overlaps = new Collider[64];
    int moving = -1, next;
    float phase;
    bool initialized;
    Quaternion heading;
    Quaternion stepHeading;
    float swingDuration;
    Vector3 velocity;
    SpiderPilot pilot;
    bool parked;
    float suspension = 1;

    public void SetPilot(SpiderPilot owner, bool driving)
    {
        pilot = owner;
        parked = !driving;
        velocity = Vector3.zero;
        stepHeading = heading;
        if (!initialized && parked) suspension = 0;
    }

    void OnEnable()
    {
        initialized = false;
        moving = -1;
        velocity = Vector3.zero;
        heading = Quaternion.Euler(0, transform.eulerAngles.y, 0);
    }

    void Update()
    {
        if (!Application.IsPlaying(gameObject)) return;
        suspension = Mathf.MoveTowards(suspension, parked ? 0 : 1, Time.deltaTime * .75f);
        if (parked || suspension < 1)
        {
            Pose(Time.deltaTime,true);
            return;
        }
        float x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        float y = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
        var camera = Camera.main;
        Move(new Vector2(x, y), camera ? camera.transform : null, Time.deltaTime);
    }

    public void Move(Vector2 input, Transform view, float dt)
    {
        Vector3 right = Vector3.ProjectOnPlane(view ? view.right : heading * Vector3.right, Vector3.up).normalized;
        Vector3 forward = Vector3.Cross(right, Vector3.up);
        float tick = Mathf.Min(dt, .1f);
        var desired = Quaternion.LookRotation(forward);
        var previous = heading;
        heading = Quaternion.RotateTowards(heading, desired, turnSpeed * tick);
        if (heading != previous && !CanEnter(transform.position))
            heading = previous;

        // Lead the next footfall through the turn, without moving planted feet.
        stepHeading = heading == previous ? heading :
            Quaternion.RotateTowards(heading, desired, turnSpeed * Mathf.Min(duration, .16f));
        velocity = Vector3.ClampMagnitude(right * input.x + forward * input.y, 1f) * moveSpeed;
        // Reject tall obstacles before the outermost leg reaches them.
        Vector3 delta = velocity * tick;
        if (delta.sqrMagnitude > 0 && CanEnter(transform.position + delta, velocity, tick))
            transform.position += delta;
        else velocity = Vector3.zero;
        Pose(dt, true);
    }

    bool CanEnter(Vector3 position, Vector3 push = default, float dt = 0)
    {
        int count = Physics.OverlapBoxNonAlloc(position + Vector3.up * 6, new Vector3(20.5f, 2, 16.5f),
            overlaps, heading, ground, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var obstacle = overlaps[i];
            if (obstacle.transform.IsChildOf(transform)) continue;
            if (push.sqrMagnitude > 0 && obstacle.TryGetComponent(out BreakableConifer tree))
            {
                var toward = obstacle.transform.position - transform.position;
                toward.y = 0;
                if (Vector3.Dot(push,toward) > 0 && !tree.Blocks(push.normalized,dt)) continue;
            }
            return false;
        }
        foreach (var leg in legs)
            if (!Contact(position, heading, leg, out _)) return false;
        return true;
    }

    void LateUpdate()
    {
        if (!Application.IsPlaying(gameObject)) Pose(0, false);
    }

    // Sweep from above so vertical faces and narrow ledges cannot hide below a single ray.
    float Surface(Vector3 center, Vector3 half, Quaternion rotation)
    {
        const float height = 40;
        int count = Physics.BoxCastNonAlloc(center + Vector3.up * height, half, Vector3.down,
            hits, rotation, 2 * height, ground, QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
            if (hits[i].distance < nearest && !hits[i].transform.IsChildOf(transform)
                && (!pilot || !hits[i].transform.IsChildOf(pilot.player.transform))
                && (!hits[i].collider.TryGetComponent<BreakableConifer>(out var trunk) || trunk.Fallen))
                nearest = hits[i].distance;
        return center.y + height - nearest;
    }

    bool Contact(Vector3 body, Quaternion bearing, Leg leg, out Vector3 point)
    {
        // Leave extension in reserve for the planted leg while its opposite set swings.
        var stance = Vector3.Lerp(leg.hip.localPosition, leg.rest, .94f);
        point = body + bearing * new Vector3(stance.x, 0, stance.z);
        point.y = Surface(point, new Vector3(1.13f, .03f, 1.13f), bearing) - .025f;
        return float.IsFinite(point.y) && point.y < body.y + 3;
    }

    public void Pose(float dt, bool walking)
    {
        if (legs == null || legs.Length != 8) return;
        if (!walking)
        {
            moving = -1;
            heading = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        }
        int requested = -1;
        for (int i = 0; i < legs.Length; i++)
        {
            var leg = legs[i];
            if (!leg.hip || !leg.knee || !leg.ankle || !leg.tip) return;
            if (moving >= 0) continue;
            if (!Contact(transform.position, heading, leg, out Vector3 target))
                target = initialized ? leg.foot : transform.position + heading * leg.rest;
            if (!initialized || !walking) leg.foot = leg.support = target;
            leg.goal = target;
            if ((requested < 0 || i % 2 == next) && Vector3.Distance(target, leg.foot) >= stride)
                requested = i % 2;
        }

        if (requested >= 0)
        {
            moving = requested;
            phase = 0;
            swingDuration = stepHeading == heading ? duration : Mathf.Min(duration, .16f);
            for (int i = moving; i < legs.Length; i += 2)
            {
                var leg = legs[i];
                leg.start = leg.foot;
                if (Contact(transform.position + velocity * swingDuration, stepHeading, leg, out var predicted))
                    leg.goal = predicted;
                Vector3 extent = (leg.goal - leg.start) * .5f;
                float top = Surface(leg.start + extent,
                    new Vector3(Mathf.Abs(extent.x) + 1.13f, .03f, Mathf.Abs(extent.z) + 1.13f), Quaternion.identity);
                leg.apex = Mathf.Max(top, Mathf.Max(leg.start.y, leg.goal.y)) + lift;
            }
        }
        phase = Mathf.Clamp01(phase + dt / Mathf.Max(.01f, swingDuration));
        if (moving >= 0)
        {
            for (int i = moving; i < legs.Length; i += 2)
            {
                var leg = legs[i];
                // Lift clear of the tallest edge before swinging, then lower onto the tread.
                float t = Mathf.SmoothStep(0, 1, (phase - .25f) * 2);
                leg.support = Vector3.Lerp(leg.start, leg.goal, t);
                leg.foot = leg.support;
                leg.foot.y = phase < .5f ? Mathf.SmoothStep(leg.start.y, leg.apex, phase * 4)
                    : Mathf.SmoothStep(leg.goal.y, leg.apex, (1 - phase) * 4);
            }
            if (phase >= 1) { next = 1 - moving; moving = -1; }
        }
        if (walking) AlignBody(dt);
        initialized = walking;
        foreach (var leg in legs) Solve(leg);
    }

    void AlignBody(float dt)
    {
        // Fit y = ax + bz + c to support heights, excluding the lift of swinging feet.
        Vector3 mean = Vector3.zero;
        foreach (var leg in legs) mean += leg.support;
        mean /= legs.Length;
        float xx = 0, xz = 0, zz = 0, xy = 0, zy = 0;
        foreach (var leg in legs)
        {
            Vector3 p = leg.support - mean;
            xx += p.x*p.x; xz += p.x*p.z; zz += p.z*p.z;
            xy += p.x*p.y; zy += p.z*p.y;
        }
        float det = Mathf.Max(.001f, xx*zz - xz*xz);
        Vector3 normal = new Vector3((xz*zy - zz*xy)/det, 1, (xz*xy - xx*zy)/det);
        Vector3 pos = transform.position;
        float height = mean.y + rideHeight - normal.x * (pos.x - mean.x) - normal.z * (pos.z - mean.z);
        var tilt = Quaternion.RotateTowards(Quaternion.identity,
            Quaternion.FromToRotation(Vector3.up, normal), maxTilt);
        float blend = initialized ? 1 - Mathf.Exp(-response * dt) : 1;
        // Smooth suspension independently so yaw stays aligned even on a side slope.
        Vector3 up = Vector3.Slerp(transform.up, tilt * Vector3.up, blend);
        var rotation = Quaternion.LookRotation(Vector3.Cross(heading * Vector3.right, up), up);
        // Enclose hull, neck and head, including their overhang when pitched.
        var offset = rotation * new Vector3(0, 0, 3.9f);
        float clearance = Surface(pos + offset, new Vector3(5.1f, 1.85f, 11.6f), rotation) - offset.y;
        if (suspension < 1)
        {
            // Sweep the actual underside instead of the wider driving envelope.
            var nose = rotation * (Vector3.forward * 11);
            float floor = Mathf.Max(Surface(pos,new Vector3(5,1.5f,7.5f),rotation),
                Surface(pos+nose,new Vector3(2.5f,1.5f,2.5f),rotation)-nose.y);
            pos.y = Mathf.SmoothStep(floor+.025f,Mathf.Max(clearance,height),suspension);
        }
        else pos.y = Mathf.Max(clearance, Mathf.Lerp(pos.y, height, blend));
        transform.SetPositionAndRotation(pos, rotation);
    }

    static void Solve(Leg leg)
    {
        // Keep the last segment vertical. Solve the raised knee from the two link lengths.
        float a = leg.knee.localPosition.x, b = leg.ankle.localPosition.x;
        Vector3 delta = leg.foot + Vector3.up * leg.tip.localPosition.x - leg.hip.position;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b) + .001f, a+b - .001f);
        Vector3 direction = delta.normalized;
        Vector3 side = Vector3.Cross(direction, Vector3.up);
        if (side.sqrMagnitude < .00001f) return;
        side.Normalize();
        float along = (a*a - b*b + distance*distance) / (2*distance);
        Vector3 upper = direction * along + Vector3.Cross(side, direction) * Mathf.Sqrt(Mathf.Max(0, a*a - along*along));
        Vector3 lower = direction * distance - upper;
        // The authored meshes run along local X, with local Z across each segment.
        leg.hip.rotation = Quaternion.LookRotation(side, Vector3.Cross(side, upper));
        leg.knee.rotation = Quaternion.LookRotation(side, Vector3.Cross(side, lower));
        leg.ankle.rotation = Quaternion.LookRotation(side, Vector3.Cross(side, Vector3.down));
    }
}
