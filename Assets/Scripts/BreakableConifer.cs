using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CapsuleCollider))]
public sealed class BreakableConifer : MonoBehaviour
{
    float pressure, lastContact;
    public bool Fallen { get; private set; }

    public bool Blocks(Vector3 direction, float dt)
    {
        if (Fallen) return false;
        if (dt <= 0) return true;
        if (Time.time - lastContact > .25f) pressure = 0;
        if (lastContact != Time.time) pressure += dt;
        lastContact = Time.time;
        float height = transform.lossyScale.y;
        if (pressure < 1.6f * Mathf.InverseLerp(28,84,height)) return true;
        Fallen = true;
        StartCoroutine(Topple(direction.normalized,height));
        return false;
    }

    IEnumerator Topple(Vector3 direction, float height)
    {
        var trunk = GetComponent<CapsuleCollider>();
        trunk.enabled = false;
        var basePoint = transform.position;
        var terrain = Terrain.activeTerrain;
        float radius = height * trunk.radius;
        if (terrain) basePoint.y = terrain.SampleHeight(basePoint) + terrain.transform.position.y;

        var stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stump.name = "Broken stump";
        stump.transform.position = basePoint + Vector3.up * .35f;
        stump.transform.localScale = new Vector3(radius*2, .4f, radius*2);
        stump.GetComponent<Renderer>().sharedMaterial = GetComponentInChildren<MeshRenderer>().sharedMaterial;

        // Find the first hillside that will support the falling trunk.
        var pivot = basePoint + Vector3.up * Mathf.Max(.68f,radius*.8f);
        float slope = -.45f;
        if (terrain)
        {
            for (float d = 3; d <= height*.85f; d+=2)
            {
                float ground = terrain.SampleHeight(pivot + direction*d) + terrain.transform.position.y;
                slope = Mathf.Max(slope,(ground + radius*.6f - pivot.y)/d);
            }
        }
        else slope = 0;

        var axis = Vector3.Cross(Vector3.up,direction);
        var rest = transform.rotation;
        var start = transform.position;
        float stop = 90 - Mathf.Atan(slope)*Mathf.Rad2Deg;
        float rate = 12, angle = 0;
        while (angle < stop)
        {
            rate += Time.deltaTime*95*Mathf.Sin((angle+8)*Mathf.Deg2Rad);
            angle = Mathf.Min(stop,angle+rate*Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(start,pivot,angle/stop),Quaternion.AngleAxis(angle,axis)*rest);
            yield return null;
        }
        // The horizontal collider becomes walkable by the leg solver.
        trunk.enabled = true;
    }
}
