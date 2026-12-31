using UnityEngine;

// Shared vertical displacement and velocity field for flat water surfaces.
public sealed class WaveGrid
{
    readonly int Columns, Rows;
    readonly float Cell, Width, Length;
    readonly bool[] dry;
    readonly int[] left, right, north, south;
    readonly float[] height, speed;
    public float[] Height => height;
    public float[] Speed => speed;
    public Vector3 Origin;

    public WaveGrid(int columns, int rows, float cell, bool[] land = null)
    {
        Columns = columns;
        Rows = rows;
        Cell = cell;
        Width = (columns - 1) * cell;
        Length = (rows - 1) * cell;
        int count = columns * rows;
        height = new float[count];
        speed = new float[count];
        dry = land ?? new bool[count];
        left = new int[count];
        right = new int[count];
        north = new int[count];
        south = new int[count];
        // Mirror the surface at solid boundaries to reflect waves back into the water.
        for (int i = 0; i < count; i++)
        {
            left[i] = i % columns == 0 || dry[i-1] ? i : i-1;
            right[i] = i % columns == columns-1 || dry[i+1] ? i : i+1;
            north[i] = i < columns || dry[i-columns] ? i : i-columns;
            south[i] = i >= count-columns || dry[i+columns] ? i : i+columns;
        }
    }

    // Balance the depression with an outward ring, even for impacts against the rim.
    public void Disturb(Vector3 p, float radius, float impulse)
    {
        Vector3 d = p-Origin;
        float x=(d.x+Width/2)/Cell, z=(d.z+Length/2)/Cell, r=radius/Cell;
        int left=Mathf.Max(0,(int)(x-2*r)), right=Mathf.Min(Columns-1,(int)(x+2*r));
        int bottom=Mathf.Max(0,(int)(z-2*r)), top=Mathf.Min(Rows-1,(int)(z+2*r));
        float core=0, ring=0;
        for(int pass=0;pass<2;pass++)
        for(int j=bottom;j<=top;j++)
        for(int k=left;k<=right;k++)
        {
            if (dry[j*Columns+k]) continue;
            float q=((k-x)*(k-x)+(j-z)*(j-z))/(r*r);
            if(q>=4) continue;
            float a=Mathf.Max(0,1-q), b=Mathf.Max(0,1-Mathf.Abs(q-1.5f)/1.5f);
            if(pass==0){core+=a*a; ring+=b;}
            else speed[j*Columns+k]+=impulse*(b*core/Mathf.Max(ring,.001f)-a*a);
        }
    }

    public void Advance(float dt, float waveSpeed, float damping, float current = 0)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt * waveSpeed / (Cell * .65f)));
        float h = dt / steps, decay = Mathf.Exp(-damping*h);
        float factor = h * waveSpeed * waveSpeed / (Cell * Cell);
        float drift = Mathf.Clamp01(current * h / Cell);
        for (int s = 0; s < steps; s++)
        {
            for (int i = 0; i < height.Length; i++)
            {
                if (dry[i]) continue;
                float sum = height[left[i]] + height[right[i]] + height[north[i]] + height[south[i]];
                speed[i] = (speed[i] + (sum - 4 * height[i]) * factor) * decay;
            }
            for (int i = 0; i < height.Length; i++) height[i] += speed[i] * h;
            if (drift <= 0) continue;
            // Walk upstream so each interpolation reads the previous state.
            for (int i = height.Length-1; i >= 0; i--)
            {
                if (dry[i]) continue;
                height[i] += (height[left[i]] - height[i]) * drift;
                speed[i] += (speed[left[i]] - speed[i]) * drift;
            }
        }
    }
}
