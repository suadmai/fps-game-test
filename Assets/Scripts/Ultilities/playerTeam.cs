using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class playerTeam : MonoBehaviour
{
    enum Teams {Attacker, Defender}

    [SerializeField] Teams team;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public string getTeam(){
        return team.ToString(); 
    }
}
