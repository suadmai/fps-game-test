using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class StreamContact : MonoBehaviour
{
    public SpiderTankIK tank;
    public Terrain bank;
    public ParticleSystem spray;
    public float halfLength = 135f;
    [Range(1, 8)] public float waveSpeed = 4.8f;
    [Range(.15f, 2)] public float damping = .68f;
    [Range(0, 2)] public float current = .8f;
    [Range(0, 2)] public float impactStrength = 1;
    [Range(0, 2)] public float wakeStrength = 1;
    const float Cell = 1f/3f;
    const int Rows = 169;
    readonly Vector3[] last = new Vector3[8];
    readonly float[] cooldown = new float[8];
    readonly bool[] wet = new bool[8];
    MeshRenderer water;
    Texture2D field;
    WaveGrid grid;
    int columns;
    bool sampled;
    float elapsed;

    void OnEnable()
    {
        if (!bank || !tank) return;
        columns = Mathf.RoundToInt(2*halfLength/Cell)+1;
        var land = new bool[Rows*columns];
        Vector3 origin = transform.position;
        for (int j=0; j<Rows; j++)
        for (int i=0; i<columns; i++)
        {
            Vector3 p = origin + new Vector3((i-columns/2)*Cell,0,(j-Rows/2)*Cell);
            land[j*columns+i] = !InWater(p);
        }
        grid = new WaveGrid(columns,Rows,Cell,land) {Origin=origin};
        field = new Texture2D(columns,Rows,TextureFormat.RFloat,false,true)
        {
            name="Stream displacement", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear
        };
        water = GetComponent<MeshRenderer>();
        var block = new MaterialPropertyBlock();
        block.SetTexture("_Field",field);
        block.SetVector("_Grid",new Vector4(origin.x,origin.z,1/(columns*Cell),1/(Rows*Cell)));
        block.SetFloat("_Cell",Cell);
        block.SetFloat("_Current",current);
        water.SetPropertyBlock(block);
        if (spray && Application.isPlaying)
        {
            var settings = spray.main;
            settings.simulationSpace = ParticleSystemSimulationSpace.World;
            settings.loop = true;
            var emission = spray.emission;
            emission.enabled = false;
            spray.Play();
        }
        sampled=false;
        elapsed=0;
        System.Array.Clear(cooldown,0,cooldown.Length);
    }

    void OnDisable()
    {
        if (spray && Application.isPlaying) spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (water) water.SetPropertyBlock(null);
        if (field) Destroy(field);
        grid=null;
    }

    public static float Bend(float x) => 5f*Mathf.Sin(.066f*x) + 2.5f*Mathf.Sin(.135f*x + .5f);

    public bool InWater(Vector3 p)
    {
        var d = p-transform.position;
        return Mathf.Abs(d.x)<halfLength && Mathf.Abs(d.z-Bend(d.x))<19 &&
            bank.SampleHeight(p)+bank.transform.position.y < transform.position.y;
    }

    void LateUpdate() => Simulate(Time.deltaTime);

    public void Simulate(float dt)
    {
        if (grid==null || !tank || dt<=0) return;
        dt=Mathf.Min(dt,.1f);
        elapsed+=dt;
        for (int i=0;i<tank.legs.Length;i++)
        {
            Vector3 foot=tank.legs[i].tip.position;
            Vector3 prev=last[i];
            last[i]=foot;
            cooldown[i]-=dt;
            float depth=transform.position.y-foot.y;
            bool submerged=depth>=0 && InWater(foot);
            bool wasWet=wet[i];
            wet[i]=submerged;
            if (!sampled || (!submerged && !wasWet)) continue;

            Vector3 motion=(foot-prev)/dt;
            Vector3 point=submerged ? foot : prev;
            point.y=transform.position.y;
            float contact=Mathf.Clamp01(depth/.85f);
            float vertical=Mathf.Clamp(motion.y,-14,14);
            if (submerged!=wasWet && cooldown[i]<=0)
            {
                float strength=Mathf.Clamp(Mathf.Abs(vertical)*.42f,1,5.2f)*impactStrength;
                grid.Disturb(point,1.45f,submerged ? strength : -.45f*strength);
                Splash(point,motion,submerged ? strength : .4f*strength);
                cooldown[i]=.1f;
            }
            if (!submerged) continue;

            // A foot can plunge and lift without completely clearing deep water.
            if (Mathf.Abs(vertical)>.05f)
                grid.Disturb(point,1.15f,-vertical*dt*3.2f*contact*impactStrength);
            Vector3 travel=Vector3.ProjectOnPlane(motion,Vector3.up)-Vector3.right*current;
            float speed=travel.magnitude;
            if (speed<.04f || wakeStrength<=0) continue;

            // Bow pressure and alternating shed vortices behind the submerged shin.
            Vector3 dir=travel/speed;
            Vector3 lateral=Vector3.Cross(Vector3.up,dir);
            float shed=Mathf.Sin(elapsed*4.2f+i*2.4f);
            float wake=wakeStrength*contact*dt*Mathf.Min(32,6*speed*speed);
            grid.Disturb(point+dir*.82f,1.05f,-wake);
            grid.Disturb(point-dir*.95f+lateral*(.55f*shed),1.1f,wake);
        }
        sampled=true;
        grid.Advance(dt,waveSpeed,damping,current);
        field.SetPixelData(grid.Height,0);
        field.Apply(false,false);
    }

    void Splash(Vector3 point,Vector3 velocity,float strength)
    {
        if (!spray || strength<=0) return;
        var drop=new ParticleSystem.EmitParams();
        Vector3 drift=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity,Vector3.up),3);
        for(int i=0;i<Mathf.RoundToInt(15*strength);i++)
        {
            float angle=Random.value*Mathf.PI*2;
            Vector3 radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            drop.position=point+radial*Random.Range(.45f,1f)+Vector3.up*.07f;
            drop.velocity=drift+radial*Random.Range(1,4f)+Vector3.up*Random.Range(2,3+strength);
            spray.Emit(drop,1);
        }
    }
}
