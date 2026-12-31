using UnityEngine;

public class Projectile : MonoBehaviour
{
    float damage;
    GameObject impact;
    bool hit;

    public void Initialize(float damageAmount, GameObject impactPrefab, float lifetime, Collider[] ownerColliders)
    {
        damage = damageAmount;
        impact = impactPrefab;
        if (ownerColliders != null)
            foreach (Collider own in GetComponentsInChildren<Collider>())
                foreach (Collider owner in ownerColliders)
                    if (own && owner && own != owner) Physics.IgnoreCollision(own, owner);
        Destroy(gameObject, Mathf.Max(0.01f, lifetime));
    }

    void OnCollisionEnter(Collision collision)
    {
        if (hit) return;
        hit = true;
        var health = collision.collider.GetComponentInParent<Health>();
        if (health)
        {
            if (health) health.reduceHealth(damage);
        }
        else if (impact && collision.contactCount > 0)
        {
            ContactPoint contact = collision.GetContact(0);
            Instantiate(impact, contact.point, Quaternion.LookRotation(contact.normal));
        }
        Destroy(gameObject);
    }
}
