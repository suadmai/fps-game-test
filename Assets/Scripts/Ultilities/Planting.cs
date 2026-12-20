using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Planting : MonoBehaviour
{

    public float plantTime;
    public TextMeshProUGUI text;
    string team;
    public bool isInside;
    float countdown;
    public bool isPlanted = false;

    // Start is called before the first frame update
    void Start()
    {
        countdown = plantTime;
    }

    // Update is called once per frame
    void Update()
    {
        if(isInside && team == "Attacker" && !isPlanted){
            //print("the player is on team : " + team);
            text.enabled = true;
            text.text = "Press [4] to plant the bomb";
            //countdown = plantTime;

            if (Input.GetKey("4")) {
                print("planting");
                countdown -= Time.deltaTime;
                print(countdown);

            }
        }

        else if(isInside && team == "Attacker" && isPlanted){
            //print("the player is on team : " + team);
            text.enabled = true;
            text.text = "Bomb planted!";
            //countdown = plantTime;
        }
        

        if(countdown <= 0){
            isPlanted = true;
        }
        else if(!isInside){
            text.enabled = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        team = other.GetComponent<playerTeam>().getTeam();
        isInside = true;
    }
    private void OnTriggerExit(Collider other)
    {
       isInside = false; 
    }
}
