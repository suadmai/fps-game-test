using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class moveParent : MonoBehaviour
{
    public float speed;
    private Vector3 aimPos;
    public Transform target;
    public WeaponOptics newChild;
    
    private Vector3 difference;
    private Vector3 parentintPos;
    private Vector3 parentfinPos;
    private WeaponOptics child;

    // Start is called before the first frame update
    void Start()
    {
        /*childintPos = child.transform.localPosition;
        aimPos = target.localPosition;
        difference = transform.position - target.position; */ 
        
        child = newChild;
        parentintPos = transform.localPosition;
        aimPos = target.localPosition;
        difference = child.getOpticPos() - target.position;
        
    }

    // Update is called once per frame
    void Update()
    {
         
    

        if(Input.GetMouseButton(1)){
            parentfinPos = calculateEndPoint();
            //transform.localPosition = parentfinPos;
            print("optic : " + child.getOpticPos());
            print("target : " + aimPos);
            print("difference : "  + difference);
            transform.localPosition = Vector3.Lerp(transform.localPosition, parentfinPos,speed * Time.deltaTime);
            
        }
        else{
            transform.localPosition = Vector3.Lerp(transform.localPosition,parentintPos, speed * Time.deltaTime);
            //parent.localPosition -= difference;
        }

    }

    public Vector3 calculateEndPoint(){
        Vector3 endpoint;
        
        if(newChild.gameObject != child.gameObject)
        {
            print("the variable has changed!");
            child = newChild;
            difference = child.getOpticPos() - target.position;
        }

        //difference = child.position - target.position;
        endpoint = parentintPos - difference;
        return endpoint;
    }

}
