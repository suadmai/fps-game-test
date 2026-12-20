using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GunRecoil : MonoBehaviour
{
    public float recoilAmount = 10.0f;
    public float recoilRecoverySpeed = 2.0f;
    public float threshold = 1.0f;

    private Quaternion initialRotation;

    void Start()
    {
        initialRotation = transform.localRotation;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            transform.localRotation *= Quaternion.Euler(-recoilAmount, 0, 0);
        }

        Quaternion newRotation = Quaternion.Lerp(transform.localRotation, initialRotation, Time.deltaTime * recoilRecoverySpeed);
        if (Quaternion.Angle(newRotation, initialRotation) < threshold)
        {
            newRotation = initialRotation;
        }
        transform.localRotation = newRotation;
    }
}
