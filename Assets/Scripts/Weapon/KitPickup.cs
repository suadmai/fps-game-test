using UnityEngine;

// A lightweight world marker; its snapshot belongs to the pickup until exchanged.
public class KitPickup : MonoBehaviour
{
    public KitSnapshot snapshot;

    public static KitPickup Spawn(KitSnapshot snapshot, Vector3 position)
    {
        var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = "Dropped Kit - " + snapshot.name;
        marker.transform.position = position;
        marker.transform.localScale = new Vector3(0.55f, 0.25f, 0.35f);
        var collider = marker.GetComponent<Collider>();
        collider.enabled = false;
        var pickup = marker.AddComponent<KitPickup>();
        pickup.snapshot = snapshot;
        return pickup;
    }
}
