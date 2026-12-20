using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Sway : MonoBehaviour
{
    public float smooth;
    public float swayMultiplier;
    float initialSmooth;
    public AnimationCurve curve;
    public Quaternion initialRot;

    // Start is called before the first frame update
    void Start()
    {
        initialSmooth = smooth;
        //initialRot = transform.localRotation;

    }

    // Update is called once per frame
    void FixedUpdate()
    {
        float bounce = curve.Evaluate(Time.deltaTime);
        float mouseX = Input.GetAxisRaw("Mouse X") * swayMultiplier;
        float mouseY = Input.GetAxisRaw("Mouse Y") * swayMultiplier;
        

        Quaternion rotationX = Quaternion.AngleAxis(mouseY, Vector3.right);
        Quaternion rotationY = Quaternion.AngleAxis(-mouseX, Vector3.up);
        Quaternion rotationZ = Quaternion.AngleAxis(-mouseX, Vector3.forward);

        Quaternion targetRotation = rotationX * rotationY * rotationZ;

        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, smooth * Time.deltaTime);

        // if(Input.GetMouseButtonDown(1)){
        //     print("aiming");
        //     smooth = 0;
        // }
        // else if(Input.GetMouseButtonUp(1)){
        //     smooth = initialSmooth;
        // }
    }
}
