using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;

public class Boundaries : MonoBehaviour
{
    public bool isInside;
    public float timer;
    float countdown;
    ColorAdjustments colorAdjustments;
    public Volume volume;
    public TextMeshProUGUI timeText;
    int iTimer;

    // Start is called before the first frame update
    void Start()
    {
        volume.profile.TryGet<ColorAdjustments>(out colorAdjustments);
        countdown = timer;
        isInside = false;
        timeText.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        iTimer = (int)countdown;
        if(isInside){
            print("Player has entered the zone");
            //print("get out from that area! You have " + countdown + " seconds");
            countdown -= Time.deltaTime; 
            //print(countdown);
            timeText.enabled = true;
            timeText.text = "Return to the battle\n" + iTimer.ToString();
        }
        if(!isInside){
            countdown = timer;
            timeText.enabled = false;
        }
    }

    /// <summary>
    /// OnTriggerEnter is called when the Collider other enters the trigger.
    /// </summary>
    /// <param name="other">The other Collider involved in this collision.</param>
    private void OnTriggerEnter(Collider other)
    {
        if(other.GetComponent<Collider>().tag == "Player"){
            isInside = true;
            colorAdjustments.saturation.value = -80;
        }
    }
    private void OnTriggerExit(Collider other) {
        if(other.GetComponent<Collider>().tag == "Player"){
            isInside = false;
            colorAdjustments.saturation.value = 100;
        }  
    }
}
