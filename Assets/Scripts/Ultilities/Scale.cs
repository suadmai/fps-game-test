using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Scale : MonoBehaviour
{

    Vector3 newScale = new Vector3(10,10,10);
    public float speed;
    public bool isScaled;
    Vector3 originalScale = new Vector3(1,1,1);
    public float timer;

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

        if(Input.GetKeyDown("y") && !isScaled && timer==0){
                timer = 3f;
                timer -= 1*Time.deltaTime;
                isScaled = true;
                transform.localScale = Vector3.Lerp(transform.localScale, newScale, speed * Time.deltaTime);
            }
            else if(Input.GetKeyDown("y") && isScaled && timer == 0){
                timer = 3f;
                timer -= 1*Time.deltaTime;
                isScaled = false;
                transform.localScale = Vector3.Lerp (transform.localScale, originalScale, speed * Time.deltaTime);
            }
        }
    }
