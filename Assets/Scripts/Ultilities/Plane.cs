using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Plane : MonoBehaviour
{

    public float sensX;
    public float sensY;
    float xRotation;
    float zRotation;
    Rigidbody rb;
    float thrust;

    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        float mouseX = Input.GetAxisRaw("Mouse X") * Time.deltaTime * sensX;
        float mouseY = Input.GetAxisRaw("Mouse Y") * Time.deltaTime * sensY;

        zRotation -= mouseX;
        xRotation -= mouseY;

        transform.localRotation = Quaternion.Euler(xRotation, 0, zRotation);

        if(Input.GetKeyDown("w")){
            print("thrust");
            rb.AddForce(0,0,20f, ForceMode.Impulse);
        }
    }
}
