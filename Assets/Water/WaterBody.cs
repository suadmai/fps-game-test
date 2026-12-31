using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class WaterBody : MonoBehaviour
{
    [Range(.1f,10)] public float drag = 2.2f;
    Rigidbody body;
    Vector3[] samples;
    Vector3 start;
    Quaternion rotation;
    float volume, thickness, radius, previousVolume;
    float wet, impact, halfSpan;
    bool ready;

    void Awake() => Prepare();

    void Prepare()
    {
        if(ready) return;
        body=GetComponent<Rigidbody>();
        start=body.position;
        rotation=body.rotation;
        var size=transform.lossyScale;
        bool sphere=TryGetComponent<SphereCollider>(out _);
        radius=.5f*Mathf.Min(size.x,size.z);
        halfSpan=sphere ? 0 : size.x*.32f;
        volume=sphere ? 4*Mathf.PI*radius*radius*radius/3 : size.x*size.y*size.z;
        int layers=sphere?6:3;
        thickness=size.y/layers;
        var list=new System.Collections.Generic.List<Vector3>();
        for(int x=0;x<6;x++)
        for(int z=0;z<6;z++)
        for(int y=0;y<layers;y++)
        {
            var point=new Vector3((x+.5f)/6-.5f,(y+.5f)/layers-.5f,(z+.5f)/6-.5f);
            if(!sphere || point.sqrMagnitude<.25f) list.Add(Vector3.Scale(point,size));
        }
        samples=list.ToArray();
        ready=true;
    }

    public void ResetBody() => Place(start,rotation);

    public void Place(Vector3 p,Quaternion q)
    {
        Prepare();
        body.position=p;
        body.rotation=q;
        body.linearVelocity=Vector3.zero;
        body.angularVelocity=Vector3.zero;
        previousVolume=0;
    }

    public float Apply(WavePool pool,float dt)
    {
        Prepare();
        float submerged=0;
        Vector3 center=body.position;
        Quaternion orientation=body.rotation;
        float share=volume/samples.Length;
        // Apply displaced-water weight at each wet sample so an uneven surface creates torque.
        foreach(var offset in samples)
        {
            Vector3 p=center+orientation*offset;
            float level=pool.Sample(p,out float flow,out Vector3 slope);
            float fraction=Mathf.Clamp01(.5f+(level-p.y)/thickness);
            if(fraction<=0) continue;
            float displaced=share*fraction;
            submerged+=displaced;
            Vector3 relative=body.GetPointVelocity(p)-Vector3.up*flow;
            Vector3 resistance=relative*Mathf.Min(.45f/dt,drag*(1+.25f*relative.magnitude));
            // Slope rocks the body. The wave energy flux (-dh/dt * gradient)
            // also transfers momentum in the direction each ripple travels.
            float attenuation=Mathf.Exp(-2f*Mathf.Max(0,level-p.y));
            const float driftGain = 12f;
            Vector3 push=-slope*(Physics.gravity.magnitude + driftGain*flow*pool.waveSpeed/radius);
            push=Vector3.ClampMagnitude(push,12f)*attenuation*pool.ripplePush;
            body.AddForceAtPosition((-Physics.gravity-resistance+push)*pool.density*displaced,p);
        }

        wet = submerged / volume;
        impact = previousVolume == 0 && submerged > 0 ? -body.linearVelocity.y : 0;
        if(impact > 2 && pool.spray)
        {
            center.y=pool.Sample(center,out _);
            pool.spray.transform.position=center;
            pool.spray.Emit(Mathf.Clamp((int)(impact*12),20,120));
        }
        previousVolume=submerged;
        return submerged;
    }

    public void EmitWaves(WavePool pool, float dt)
    {
        Vector3 center = body.position;
        if (impact > 1)
            pool.Disturb(center, radius * 1.45f, Mathf.Min(6f, impact * .76f) * pool.impactStrength);

        if (wet <= 0 || wet >= 1) return;
        // Fade out when the object leaves the water or becomes fully submerged.
        float coupling = 4 * wet * (1 - wet);
        float heave = body.linearVelocity.y;
        if (Mathf.Abs(heave) > .015f)
            pool.Disturb(center, radius, Mathf.Clamp(-heave * coupling * dt * 11, -1f, 2f)
                * pool.secondaryRipples);

        // A pitching plank can displace water at both ends even at zero center velocity.
        if (halfSpan > 0)
        {
            Vector3 arm = body.rotation * Vector3.right * halfSpan;
            float pitch = Vector3.Cross(body.angularVelocity, arm).y;
            if (Mathf.Abs(pitch) > .02f)
            {
                float impulse = Mathf.Clamp(pitch * coupling * dt * 8, -.8f, .8f) * pool.secondaryRipples;
                pool.Disturb(center + arm, radius * .8f, -impulse);
                pool.Disturb(center - arm, radius * .8f, impulse);
            }
        }

        // A moving pressure pair raises a bow crest and draws down the trailing water.
        Vector3 travel = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
        float speed = travel.magnitude;
        if (speed < .04f || pool.wakeStrength == 0) return;
        Vector3 direction = travel / speed;
        float reach = radius + halfSpan * Mathf.Abs(Vector3.Dot(direction, body.rotation * Vector3.right));
        Vector3 bow = direction * reach * .8f;
        float wake = pool.wakeStrength * coupling * dt * Mathf.Min(30, 12 * speed * speed);
        pool.Disturb(center + bow, radius * .92f, -wake);
        pool.Disturb(center - bow, radius * .92f, wake);
    }
}
