/***
Author: Xinyu Lin
Explain: Command Test
findTarget and follow player after 10 s

***/


using UnityEngine;
public enum commandType
{
    move,
    follow,
    //follow the player
    attack,
    //find the cloeset target and attack it
    defend,
    //stay in the position and attack any enemy that comes close
}

public class CommandSystem : MonoBehaviour
{

    /*
     This emulate the command system, which will send commands to the units

    */

    public GameObject[] selectedUnits;
    private float commandInterval = 10f;


    void Start()
    {
        selectedUnits = GameObject.FindGameObjectsWithTag("Unit");
        foreach (var item in selectedUnits)
        {
            Debug.Log("Executing attack command for: " + item.name);

            //move forward 
            //MoveCommand moveCommand = new MoveCommand(item, new Vector3(item.transform.position.x + 15, item.transform.position.y, item.transform.position.z));
            AttackCommand attackCommand = new AttackCommand(item);
            attackCommand.Execute();
        }
    }

    private float nextDamageTime;
    private bool hasExecuted;

    private void OnEnable()
    {
        nextDamageTime = Time.time + 10f;
        hasExecuted = false;
    }

    private void FixedUpdate()
    {
        if (hasExecuted || Time.time < nextDamageTime) return;
        hasExecuted = true;


        selectedUnits = GameObject.FindGameObjectsWithTag("Unit");
        foreach (var item in selectedUnits)
        {
            Debug.Log("Executing follow command for: " + item.name);
            //Command
            FollowCommand followCommand = new FollowCommand(item, GameObject.FindGameObjectWithTag("Player"));
            followCommand.Execute();
        }


    }
}
