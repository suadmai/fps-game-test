using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CalculateInverse : MonoBehaviour
{
    public Transform reference;
    public Transform obj;

    public Vector3 invRef;
    public Vector3 invTrans;

    // Start is called before the first frame update
    void Start()
    { 
        invRef = -reference.InverseTransformPoint(transform.position);
        invTrans = obj.localPosition;  
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
