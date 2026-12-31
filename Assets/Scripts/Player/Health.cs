using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float health;
    public bool hasShield;
    public float shieldHealth;
    public AudioClip killSound;
    public AudioClip shieldBreak;
    public AudioSource source;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(health <= 0){
            Debug.Log("I'm ded");
            var manager = GetComponentInChildren<WeaponManager>(true);
            if (!manager) manager = GetComponentInParent<WeaponManager>();
            if (manager) manager.DropKit();
            if (source && killSound) source.PlayOneShot(killSound);
            Destroy(this.gameObject);
        }
    }

    public void reduceHealth(float damage){
        Debug.Log("Ouch! I received " + damage + " damage!");
        if(!hasShield){
            this.health -= damage;
        }
        else if(hasShield){
            //this.health -= 0.3f*damage;
            shieldHealth -= damage;
            Debug.Log("I sustained " + 0.3f*damage + " damage!\nShield integrity : "+ shieldHealth);
            
            if(shieldHealth <= 0){
                hasShield = false;
                print("shield destroyed");
                if (source && shieldBreak) source.PlayOneShot(shieldBreak);
            }
        }
    }
}
