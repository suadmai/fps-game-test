using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class delta : MonoBehaviour
{
    public float slideTimer;
    public Text display; 

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        slideTimer -= Time.deltaTime;
        print(slideTimer);

        if(slideTimer <= 0){
            print("time's up!");
        }
    }

    private void FixedUpdate()
    {
        
    }
}
