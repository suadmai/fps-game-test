using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Inverse : MonoBehaviour
{
    public float speed;

    public Transform reference;
    public Transform obj1;
    private Transform obj;
    public Transform obj2;

    private Vector3 invRef;
    public Vector3 invTrans;
    private Vector3 invTrans2;
    private Vector3 distance;

    private Vector3 adjustment;

    public Vector3 initialPosition;
    public Vector3 targetPos;

    public bool isSprinting = false;
    public Transform weaponModel;

    // Start is called before the first frame update
    void Start()
    {
        initialPosition = transform.localPosition;
        obj = obj1;
        
        invRef = -reference.InverseTransformPoint(transform.position);
        invTrans = obj.localPosition;
        invTrans2 = -obj2.InverseTransformPoint(transform.position);

        adjustment = invRef - invTrans;
        distance = invTrans2 - invRef;
        targetPos = initialPosition + distance + adjustment;        
    }

    // Update is called once per frame
    void Update()
    {
        
        

        if(Input.GetMouseButton(1)){
            transform.localPosition = Vector3.Slerp(transform.localPosition, targetPos,speed * Time.deltaTime);
        }
        // else if(playerController.GetSprint() == false){
        // else if(!isSprinting){
        //     transform.localPosition = Vector3.Slerp(transform.localPosition, initialPosition,speed * Time.deltaTime);
        //     invTrans = -obj.InverseTransformPoint(transform.position);
        //     invTrans2 = -obj2.InverseTransformPoint(transform.position);
        //     distance = invTrans2 - invTrans;
        //     targetPos = initialPosition + distance;
        // }
        else{
            transform.localPosition = Vector3.Slerp(transform.localPosition, initialPosition,speed * Time.deltaTime);
        }
        //     invTrans = -obj.InverseTransformPoint(transform.position);
        //     invTrans2 = -obj2.InverseTransformPoint(transform.position);
        //     distance = invTrans2 - invTrans;
        //     targetPos = initialPosition + distance;
        // }
        
        if(obj1.gameObject != obj.gameObject){
            print("the variable has changed!");
            obj = obj1;
            
            invTrans = obj.localPosition;
            adjustment = invRef - invTrans;
            targetPos = initialPosition + distance + adjustment;  
        }

    }
    
}
