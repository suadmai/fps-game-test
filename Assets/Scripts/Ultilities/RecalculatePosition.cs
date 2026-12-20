using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RecalculatePosition : MonoBehaviour
{

    public float speed;
    public WeaponOptics obj;
    public center center;
    private float rad;

    // Start is called before the first frame update
    void Start()
    {
        rad = transform.rotation.eulerAngles.y * Mathf.Deg2Rad;
        print(rad);

        print("opticPos = " + obj.getOpticPos());
        print("centerPos = " + center.getCenterPos());
        print("rotation = " + rad);

        print("the corrected position of the child is : " + recalculatePosition(obj.getOpticPos()));
        print("the corrected position of the target is : " + recalculatePosition(center.getCenterPos()));
            

    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetMouseButton(1)){
            
            print("x,y,z = " + obj.getOpticPos());
            print("rotation = " + rad);
            print("the corrected position of the child is : " + recalculatePosition(obj.getOpticPos()));
            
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
}
