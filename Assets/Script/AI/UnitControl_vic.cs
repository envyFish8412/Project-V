using System.Collections.Generic;
using System.ComponentModel;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SearchService;

public enum unitState
{
    findTarget,
    // search for the closest enemy
    attack,
    // attacking enemy
    move,
    // move to a specific location
    follow,
    defend,
    // attack any enemy that comes close, do not leave the current position
    dead

}


public class UnitControl : MonoBehaviour
{
    NavMeshAgent agent;
    [SerializeField]
    private unitState currentState;
    float attackRange = 4.0f;
    float searchRange = 10.0f;
    GameObject target;

    private bool isFollowing = false;
    Vector3 moveDestination;
    [SerializeReference]
    List<ICommand> commands = new();


    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

    }

    void Update()
    {
        switch (currentState)
        {
            case unitState.findTarget:
                if (agent.remainingDistance < 0.1f)
                {
                    currentState = unitState.attack;
                    handleStateTransition(currentState);
                }
                break;

            case unitState.attack:
                // If there is no target, transit to findTarget state
                if (checkForAvaliableTarget(searchRange) == null)
                {
                    currentState = unitState.findTarget;
                    handleStateTransition(currentState);
                }
                break;
            case unitState.defend:

                // attack any enemy that comes close, do not leave the current position
                break;
            case unitState.dead:
                Debug.Log(gameObject.name + "Unit is dead");
                break;
        }

        if (currentState == unitState.follow)
        {
            if (target != null)
            {
                moveDestination = target.transform.position;
                agent.SetDestination(moveDestination);
            }
        }
    }
    private GameObject checkForAvaliableTarget(float searchRange)
    {

        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance < searchRange)
            {
                searchRange = distance;
                target = enemy;
            }
        }
        return target;
    }

    void handleStateTransition(unitState currentState)
    {
        switch (currentState)
        {
            case unitState.findTarget:

                //search for the closest enemy in the searchRange set it as the agent target
                target = checkForAvaliableTarget(searchRange);
                if (target != null)
                {
                    agent.SetDestination(target.transform.position);
                }
                break;
            case unitState.attack:
                // If there is no target, transit to findTarget state
                if (/* no target available */false)
                {
                    currentState = unitState.findTarget;
                }
                break;
            case unitState.defend:
                // attack any enemy that comes close, do not leave the current position
                break;

            case unitState.move:
                agent.SetDestination(moveDestination);
                break;

            case unitState.dead:
                Debug.Log(gameObject.name + "Unit is dead");
                break;
        }
    }

    public void MoveTo(Vector3 destination)
    {
        moveDestination = destination;
        currentState = unitState.move;
        handleStateTransition(currentState);
    }

    public void followTarget(GameObject target)
    {
        currentState = unitState.follow;
        this.target = target;
        handleStateTransition(currentState);
    }
}
