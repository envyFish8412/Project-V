/***
Author: Xinyu Lin
Explain: Command Test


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
    public GameObject[] selectedUnits;

    void Start()
    {
        selectedUnits = GameObject.FindGameObjectsWithTag("Unit");
        foreach (var item in selectedUnits)
        {
            Debug.Log("Executing move command for: " + item.name);

            //move forward 
            //MoveCommand moveCommand = new MoveCommand(item, new Vector3(item.transform.position.x + 15, item.transform.position.y, item.transform.position.z));


            //FollowCommand followCommand = new FollowCommand(item, GameObject.FindGameObjectWithTag("Player"));
            //followCommand.Execute();

            AttackCommand attackCommand = new AttackCommand(item);
            attackCommand.Execute();
        }
    }

}
