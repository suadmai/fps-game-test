using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SwitchWeapons : MonoBehaviour
{
    public GameObject[] Weapon;
    int currentItem;
    int endItem;

    // Start is called before the first frame update
    void Start()
    {
        endItem = Weapon.Length-1;
        currentItem = 0;
        SwitchWeapon(currentItem);

    }

    // Update is called once per frame
    void Update()
    {

        var holder = Weapon[currentItem].GetComponent<Aiming>();
        if (holder && holder.InInspection) return;
        if(Input.GetKeyDown("1")){
            SwitchWeapon(0);
        }
        else if(Input.GetKeyDown("2")){
            SwitchWeapon(1);
        }
        else if(Input.GetKeyDown("3")){
            SwitchWeapon(2);
        }
        else if(Input.GetAxis("Mouse ScrollWheel") < 0){
            if(currentItem == endItem){
                SwitchWeapon(0);
            }
            else{
                SwitchWeapon(currentItem+1);
            }
        }
        else if(Input.GetAxis("Mouse ScrollWheel") > 0){
            if(currentItem == 0){
                SwitchWeapon(endItem);
            }
            else{
                SwitchWeapon(currentItem-1);
            }
        }
        
    }

    void SwitchWeapon(int weaponNum){
        if(currentItem == weaponNum && Weapon[currentItem].activeSelf){
            //do nothing
        }
        else{
            Weapon[currentItem].SetActive(false);
            currentItem = weaponNum;
            Weapon[weaponNum].SetActive(true);   
        }
        
    }
}
