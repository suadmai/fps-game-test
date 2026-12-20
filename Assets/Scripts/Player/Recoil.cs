using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Recoil : MonoBehaviour
{
    private Vector3 currentRotation;
    private Vector3 targetRotation;

    public float mouseY;
    public float recoil;

    [SerializeField] private float snapiness;
    [SerializeField] private float returnSpeed;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {   
        mouseY = Mathf.Abs(Input.GetAxisRaw("Mouse Y")*25);

        currentRotation = Vector3.Slerp(currentRotation, targetRotation, snapiness * Time.deltaTime);
        transform.localRotation = Quaternion.Euler(currentRotation);

        targetRotation = Vector3.Lerp(targetRotation, Vector3.zero, returnSpeed * Time.deltaTime);
    }

    public void RecoilFire(float recoilX, float recoilY, float recoilZ){
  
        recoil = Mathf.Abs(recoilX);

        print("managing recoil!");
        //print(Mathf.Abs(mouseY) + " " + Mathf.Abs(recoilX*0.1f));
        targetRotation += new Vector3(recoilX + mouseY, Random.Range(-recoilY,recoilY), Random.Range(-recoilZ, recoilZ));
        
    }
}
