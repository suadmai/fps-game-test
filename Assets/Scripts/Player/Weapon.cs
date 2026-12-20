using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class Weapon : MonoBehaviour
{
    public enum WeaponType{
        fullauto,
        semiauto,
        burst
    };

    Aiming holder;
    private int cycle = 1;
    public WeaponType weaponType;

    public int burstRounds;

    public bool canCycle = false;

    public float fireRate;
    private float lastfired;
    
    public GameObject bullet;
    public Transform muzzle;
    public float speed;
    public int currAmmo;
    public int magazineSize;
    public int totalAmmo;
    public float Damage;
    
    GunAnimationController animController;
    private bool isShooting; 
    public TextMeshProUGUI ammoCounter;
    public AudioSource source;
    public AudioClip clip;

    public GameObject joint;
    [SerializeField] private float recoilX;
    [SerializeField] private float recoilY;
    [SerializeField] private float recoilZ;
    Recoil recoil;

    // Start is called before the first frame update
    void Start()
    {
        cycle = 1;
        //animator = GetComponent<Animator>();
        holder = GetComponentInParent<Aiming>();
        animController = GetComponent<GunAnimationController>();
        recoil = joint.GetComponent<Recoil>();

       switch (weaponType) {
            case WeaponType.fullauto : cycle = 1;break;
            case WeaponType.semiauto : cycle = 2;break;
            case WeaponType.burst : cycle = 3;break;
       }

    }

    // Update is called once per frame
    void Update()
    {  
        if (holder && holder.BlocksWeaponInput) return;
        switch(cycle){
            case 1: weaponType=WeaponType.fullauto; break;
            case 2: weaponType=WeaponType.semiauto; break;
            case 3: weaponType=WeaponType.burst; break;
        }

    if(Input.GetKeyDown("b") && canCycle){
        if(cycle <3)
        cycle += 1;
        else
        cycle = 1;
    }

        switch(weaponType)
                {
                case WeaponType.fullauto : 
                
                if(Input.GetMouseButton(0)){
                    fullAuto();
                }
                // else if(Input.GetKeyDown("r")){
                //     reload();
                // }
                break;

                case WeaponType.semiauto : 
                
                if(Input.GetMouseButtonDown(0)){
                    semiauto();
                        }
                // else if(Input.GetKeyDown("r")){
                //     reload();
                //         }
                break;

                case WeaponType.burst : 
                
                if(Input.GetMouseButtonDown(0))
                {
                    StartCoroutine(burst());
                }
                // else if(Input.GetKeyDown("r"))
                // {
                //     reload();
                // }
                break;

                }
            if(Input.GetKeyDown("r")){
                reload();
            }

        ammoCounter.text = currAmmo + "/" + totalAmmo + "\n" + weaponType;

    }

    void fullAuto(){
        if(currAmmo != 0){                       
            if (Time.time - lastfired > 1 / fireRate)
            {
                lastfired = Time.time;
                shootBullet();
            }
        }
        else{
            Debug.Log("Out of ammo!");
        }
    }

    void semiauto(){
        if(currAmmo != 0){
            shootBullet();
        }
        else{
            Debug.Log("Out of ammo!");
        }
    }
    
    IEnumerator burst(){
        for(int i = 0; i< burstRounds; i++){
            if (holder && holder.BlocksWeaponInput) yield break;
            if(currAmmo != 0){
              shootBullet();  
            }
            else{
                print("Out of ammo!");
                break;
            }

        yield return new WaitForSeconds(1/fireRate);
       } 
    }

    void shootBullet(){
        animController.Shooting();
        source.PlayOneShot(clip);
        recoil.RecoilFire(recoilX,recoilY,recoilZ);
        GameObject bulletClone = Instantiate(bullet, muzzle.position, muzzle.rotation);
        Rigidbody bulletRb;
        bulletRb = bulletClone.GetComponent<Rigidbody>();
        bulletClone.GetComponent<bullet>().setDamage(Damage);
        bulletRb.AddForce(muzzle.forward * speed);
        currAmmo--;
        Destroy(bulletClone,5f);
    }


    void reload(){

        int ammoDif;

        if(currAmmo == magazineSize){
            Debug.Log("Weapon reloaded!");
        }
        else{
            if(totalAmmo > 0){
                if(totalAmmo >= magazineSize){
                    ammoDif = magazineSize - currAmmo;
                    totalAmmo = totalAmmo - ammoDif;
                    currAmmo = currAmmo + ammoDif;
                    
                    
                }
                else if(totalAmmo < magazineSize){
                    currAmmo = currAmmo + totalAmmo;
                    if(currAmmo >= magazineSize){
                        ammoDif = currAmmo - magazineSize;
                        currAmmo = magazineSize;
                        totalAmmo = ammoDif;
                    }
                    else if(currAmmo < magazineSize){
                        totalAmmo = 0;
                    }
                    
                }
            }
            else{
                Debug.Log("Out of ammo!");
            }
        } 
    }
}
