using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GunAnimationController : MonoBehaviour
{
    public Animator animator;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Walking(){
        animator.SetBool("Walk", true);
        animator.SetBool("Sprint", false);
        animator.SetBool("Idle", false);
    }

    public void Idling(){
       animator.SetBool("Idle", true);
       animator.SetBool("Sprint", false);
       animator.SetBool("Walk", false);
    }

    public void Shooting(){
        animator.SetTrigger("Shoot");
    }

    public void Sprinting(){
        animator.SetBool("Sprint", true);
        animator.SetBool("Idle", false);
       
    }
}
