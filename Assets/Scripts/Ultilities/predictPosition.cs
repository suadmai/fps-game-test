using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class predictPosition : MonoBehaviour
{
    public Transform obj;
    public Transform parent;
    private Vector3 projectedPosition;
    public Vector3 angle;

    // Start is called before the first frame update
    void Start()
    {
        angle = parent.transform.localEulerAngles;
        print("the parent is rotated at:" + angle);
        print("after rotation, the parent is at:" + (angle-angle));
        projectedPosition = rotateAroundPivot(obj.transform.position, parent.transform.position, angle);
        print("the child will be at" + projectedPosition);
        obj.transform.position = projectedPosition;
    }

    // Update is called once per frame
    void Update()
    {

        // projectedPosition = rotateAroundPivot(obj.transform.position, parent.transform.position, angle);
        // //print("the child will be at" + projectedPosition);

        // angle = parent.transform.localEulerAngles;
        // obj.transform.position = projectedPosition;
    }

    private Vector3 rotateAroundPivot(Vector3 obj, Vector3 parent, Vector3 angle){
        return (Quaternion.Euler(-angle) * (obj - parent) + parent);
    }
}
