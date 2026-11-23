/***
Author: Xinyu Lin
Explain: Simple Navigation Test, not in use anymore


***/

using UnityEngine;
using UnityEngine.AI;


public class SimpleNavigation : MonoBehaviour
{

    NavMeshAgent agent;
    public Transform destination;
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
    }
    void Update()
    {
        if (agent.remainingDistance < 0.1)
        {
            agent.SetDestination(destination.position);
        }
    }
}
