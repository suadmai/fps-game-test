using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RotationTest : MonoBehaviour
{
    public float speed;
    public WeaponOptics optic;
    private WeaponOptics sight;
    public center target;
    private Vector3 difference;

    private Vector3 initialPos;
    private Vector3 targetPos;
    private float rad;

    // Start is called before the first frame update
    void Start()
    {

        sight = optic;
        initialPos = transform.localPosition;
        rad = transform.rotation.eulerAngles.y * Mathf.Deg2Rad;
        
        print("child " + sight.getOpticPos());
        print("target " + target.getCenterPos());

        print("corrected child " + recalculatePosition(sight.getOpticPos()));
        print("corrected target " + recalculatePosition(target.getCenterPos()));

        print("initial position : " + initialPos);
        print("difference = " + (recalculatePosition(target.getCenterPos()) - recalculatePosition(sight.getOpticPos())));
        print("final position : " + calculateEndPoint());
        targetPos = calculateEndPoint();
        
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetMouseButton(1)){

            
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos,speed * Time.deltaTime);
            
        }
        else{
            
            transform.localPosition = Vector3.Lerp(transform.localPosition,initialPos, speed * Time.deltaTime);
        }

        if(sight.gameObject != optic.gameObject){
            print("the variable has changed!");
            //initialPos = transform.localPosition;
            sight = optic;
            targetPos = calculateEndPoint();

            print("new child " + sight.getOpticPos());
            print("target " + target.getCenterPos());

            print("new corrected child " + recalculatePosition(sight.getOpticPos()));
            print("corrected target " + recalculatePosition(target.getCenterPos()));

            print("new initial position : " + initialPos);
            print("new difference = " + (recalculatePosition(target.getCenterPos()) - recalculatePosition(sight.getOpticPos())));
            print("new final position : " + calculateEndPoint());
        }
    }

    public Vector3 recalculatePosition(Vector3 rawPosition){
        
        Vector3 correctedPosition;
        float x;
        float y; 
        float z;

        x = rawPosition.x;
        y = rawPosition.y;
        z = rawPosition.z;

        float finalX = (x * Mathf.Cos(rad)) - (z * Mathf.Sin(rad));
        float finalZ = (z * Mathf.Cos(rad)) + (x * Mathf.Sin(rad));

        correctedPosition = new Vector3(finalX, y, finalZ);
        
        return correctedPosition;
    }

    //needs correction for x axis too!

    public Vector3 calculateEndPoint(){
        Vector3 endpoint;

        difference = recalculatePosition(target.getCenterPos()) - recalculatePosition(sight.getOpticPos());
        endpoint = initialPos + difference;

        return endpoint;
    }
}
