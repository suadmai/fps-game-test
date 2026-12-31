using UnityEngine;

[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
[DefaultExecutionOrder(-50)]
public sealed class WavePool : MonoBehaviour
{
    public const int Columns = 169, Rows = 121;
    public const float Width = 14, Length = 10, Cell = Width / (Columns - 1);
    [Range(.5f, 5)] public float waveSpeed = 3.6f;
    [Range(.1f, 3)] public float damping = .75f;
    [Min(1)] public float density = 1000;
    [Range(0, 4)] public float ripplePush = 1.5f;
    [Header("Object-generated waves")]
    [Range(0, 2)] public float impactStrength = 1f;
    [Range(0, 2)] public float secondaryRipples = 1f;
    [Range(0, 2)] public float wakeStrength = 1f;
    public Camera view;
    public WaterBody dropPrefab;
    public WaterBody[] floats;
    public ParticleSystem spray;
    const int Count = Rows * Columns;
    readonly WaveGrid grid = new WaveGrid(Columns, Rows, Cell);
    float[] height => grid.Height;
    float[] speed => grid.Speed;
    readonly Vector3[] points = new Vector3[Count], normals = new Vector3[Count];
    readonly WaterBody[] drops = new WaterBody[10];
    Mesh surface;
    int cursor;
    float lastRipple;
    public float levelChange { get; private set; }

    void OnEnable()
    {
        surface = new Mesh {name = "Wave grid", hideFlags = HideFlags.DontSave};
        surface.MarkDynamic();
        int[] triangles = new int[(Rows-1)*(Columns-1)*6];
        int t = 0;
        for(int z=0; z<Rows; z++)
        for(int x=0; x<Columns; x++)
        {
            int i = z*Columns+x;
            points[i] = new Vector3(x*Cell-Width/2, 0, z*Cell-Length/2);
            if (x == Columns-1 || z == Rows-1) continue;
            triangles[t++] = i; triangles[t++] = i+Columns; triangles[t++] = i+1;
            triangles[t++] = i+1; triangles[t++] = i+Columns; triangles[t++] = i+Columns+1;
        }
        Draw();
        surface.triangles = triangles;
        surface.bounds = new Bounds(Vector3.zero, new Vector3(Width, 4, Length));
        GetComponent<MeshFilter>().sharedMesh = surface;
    }

    void OnDisable()
    {
        if (!surface) return;
        GetComponent<MeshFilter>().sharedMesh = null;
        if (Application.IsPlaying(gameObject)) Destroy(surface);
        else DestroyImmediate(surface);
    }

    void Update()
    {
        if (!Application.IsPlaying(gameObject) || !view) return;
        if (Input.GetKeyDown(KeyCode.R)) ResetPool();
        Ray ray = view.ScreenPointToRay(Input.mousePosition);
        if (!new UnityEngine.Plane(Vector3.up, transform.position).Raycast(ray, out float distance)) return;
        Vector3 p = ray.GetPoint(distance);
        Vector3 local = p - transform.position;
        if (Mathf.Abs(local.x)>Width/2 || Mathf.Abs(local.z)>Length/2) return;
        if (Input.GetMouseButtonDown(0) || (Input.GetMouseButton(0) && Time.time >= lastRipple+.12f))
        {
            Disturb(p, .7f, 5f);
            lastRipple = Time.time;
        }
        if (Input.GetMouseButtonDown(1)) Drop(p);
    }

    public void Drop(Vector3 p)
    {
        Vector3 d = p-transform.position;
        p = transform.position + new Vector3(Mathf.Clamp(d.x,-6.55f,6.55f),3,Mathf.Clamp(d.z,-4.55f,4.55f));
        if (!drops[cursor]) drops[cursor] = Instantiate(dropPrefab, p, Quaternion.identity);
        var ball = drops[cursor];
        ball.gameObject.SetActive(true);
        ball.Place(p, Quaternion.identity);
        cursor = (cursor+1)%drops.Length;
    }

    public void ResetPool()
    {
        System.Array.Clear(speed,0,Count);
        System.Array.Clear(height,0,Count);
        levelChange = 0;
        foreach(var b in drops) if(b) b.gameObject.SetActive(false);
        foreach(var b in floats) b.ResetBody();
        if(spray) spray.Clear();
        cursor = 0;
    }

    // Bilinear sampling keeps the physics and rendered surface on the same grid.
    public float Sample(Vector3 p, out float velocity) => Sample(p, out velocity, out _);

    public float Sample(Vector3 p, out float velocity, out Vector3 slope)
    {
        Vector3 d = p-transform.position;
        float x = Mathf.Clamp((d.x+Width/2)/Cell,0,Columns-1);
        float z = Mathf.Clamp((d.z+Length/2)/Cell,0,Rows-1);
        int ix = Mathf.Min((int)x,Columns-2), iz = Mathf.Min((int)z,Rows-2);
        int i = iz*Columns+ix;
        float Blend(float[] f) => Mathf.Lerp(Mathf.Lerp(f[i],f[i+1],x-ix),
            Mathf.Lerp(f[i+Columns],f[i+Columns+1],x-ix),z-iz);
        velocity = Blend(speed);
        // Differentiate the same bilinear patch used for buoyancy.
        float dx = Mathf.Lerp(height[i+1]-height[i], height[i+Columns+1]-height[i+Columns], z-iz);
        float dz = Mathf.Lerp(height[i+Columns]-height[i], height[i+Columns+1]-height[i+1], x-ix);
        slope = new Vector3(dx,0,dz) / Cell;
        return transform.position.y+levelChange+Blend(height);
    }

    public void Disturb(Vector3 p, float radius, float impulse)
    {
        grid.Origin = transform.position;
        grid.Disturb(p, radius, impulse);
    }

    void FixedUpdate()
    {
        if (!Application.IsPlaying(gameObject)) return;
        Advance(Time.fixedDeltaTime);
    }

    public void Advance(float dt)
    {
        float volume = 0;
        foreach(var b in floats) volume += b.Apply(this,dt);
        foreach(var b in drops) if(b && b.gameObject.activeSelf) volume += b.Apply(this,dt);
        levelChange = volume/(Width*Length);
        // Every body samples the same surface before any of them emit new waves.
        foreach(var b in floats) b.EmitWaves(this,dt);
        foreach(var b in drops) if(b && b.gameObject.activeSelf) b.EmitWaves(this,dt);
        grid.Advance(dt, waveSpeed, damping);
    }

    void LateUpdate()
    {
        if(Application.IsPlaying(gameObject)) Draw();
    }

    public void Draw()
    {
        for(int i=0;i<Count;i++)
        {
            points[i].y=height[i]+levelChange;
            int x=i%Columns;
            normals[i]=new Vector3(height[x==0?i:i-1]-height[x==Columns-1?i:i+1],2*Cell,
                height[i<Columns?i:i-Columns]-height[i>=Count-Columns?i:i+Columns]).normalized;
        }
        surface.vertices=points;
        surface.normals=normals;
    }
}
