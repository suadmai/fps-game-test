using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class Portal : MonoBehaviour
{
    public Transform endPoint;
    public AudioSource source;
    public AudioClip clip;
    LensDistortion lensDistortion;
    public Volume volume;
    bool enteredPortal;
    Collider obj;

    // Start is called before the first frame update
    void Start()
    {
        volume.profile.TryGet<LensDistortion>(out lensDistortion);
    }

    // Update is called once per frame
    void Update()
    {
        if(enteredPortal){
            print("entered portal");
            source.PlayOneShot(clip);
            obj.transform.position = endPoint.position;
            obj.transform.rotation = endPoint.rotation;
            enteredPortal = false;
            }
    }

    private void OnTriggerEnter(Collider collider){
            obj = collider;
            enteredPortal = true;
    }
}
