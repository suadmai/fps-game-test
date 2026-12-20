using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterMovement : MonoBehaviour
{
    public float speed = 10.0f;
    public float sprintSpeed = 20.0f;
    public float crouchSpeed = 5.0f;
    public float slideSpeed = 15.0f;

    private CharacterController characterController;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
    }

    void Update()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        float currentSpeed = speed;

        if (Input.GetKey(KeyCode.LeftShift))
        {
            currentSpeed = sprintSpeed;
        }
        else if (Input.GetKey(KeyCode.C))
        {
            currentSpeed = crouchSpeed;
            //characterController.height = 1.0f;
        }
        else if (Input.GetKeyDown(KeyCode.Space))
        {
            currentSpeed = slideSpeed;
        }
        else
        {
            //characterController.height = 2.0f;
        }

        transform.position = transform.position + new Vector3(horizontal, 0, vertical) * currentSpeed * Time.deltaTime;
    }
}

