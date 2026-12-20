using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class bullet : MonoBehaviour
{
    float damage;
    public GameObject bullethole;
    Rigidbody bulletRb;
    //bulletRb = this.GetComponent<Rigidbody>();

    // Start is called before the first frame update
    void Start()
    {
        //Debug.Log("i deal damage : " + getDamage());
    }

    private void OnCollisionEnter(Collision collision) {
        
        if(collision.gameObject.tag == "Enemy"){
            collision.gameObject.GetComponent<Health>().reduceHealth(damage);
            Destroy(this.gameObject);
        }
        else if(collision.gameObject.tag == "Player"){
            //Destroy(this.gameObject);
            Debug.Log("hit player");
        }
        else{
            DestroyBullet();
        }
    }

    public void setDamage(float damage){
        this.damage = damage;
    }

    public float getDamage(){
        return damage;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void DestroyBullet(){
        Instantiate(bullethole, transform.position, transform.rotation);
        Destroy(gameObject);
    }
}
