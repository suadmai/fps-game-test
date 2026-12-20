using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Relative : MonoBehaviour
{
    public float speed;
    public WeaponOptics sight;
    public center target;
    private Vector3 difference;

    private Vector3 initialPos;
    private Vector3 targetPos;
    private float rad;

    // Start is called before the first frame update
    void Start()
    {
        initialPos = transform.localPosition;
        rad = transform.rotation.eulerAngles.y * Mathf.Deg2Rad;

        //difference = target.position - sight.getOpticPos();
        //difference = new Vector3(7,0,0);
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetMouseButton(1)){
            targetPos = calculateEndPoint();
            print("parent : " + initialPos + "\n + difference :" + difference + "\nfinal position : "+targetPos);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos,speed * Time.deltaTime);
            
        }
        else{
            transform.localPosition = Vector3.Lerp(transform.localPosition,initialPos, speed * Time.deltaTime);
        }
    }

    public Vector3 calculateEndPoint(){
        Vector3 endpoint;
        Vector3 finalPosition;
        float x;
        float y; 
        float z;

        difference = target.getCenterPos() - sight.getOpticPos();
        endpoint = initialPos + difference;

        x = endpoint.x;
        y = endpoint.y;
        z = endpoint.z;

        float finalX = x * Mathf.Cos(rad ) - y * Mathf.Sin(rad);
        float finalZ = z * Mathf.Cos(rad) + x * Mathf.Sin(rad);

        finalPosition = new Vector3(finalX, y, finalZ);
        
        return finalPosition;
    }

    //needs correction for x axis too!
}
