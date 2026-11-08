/***
Author: Xinyu Lin
Explain:


***/


using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using Unity.Collections;
using UnityEngine;

public enum squadType
{
    typeA,
    typeB,
    typeC,
    typeD,
    enemy
}


public class FUnitSelector : MonoBehaviour
{
    GameObject[] allUnits;
    [SerializeField]
    GameObject[] selectedUnits;
    public PlayerInputHandler playerInputHandler;


    public CommandWheel commandWheel;
    void OnEnable()
    {
        commandWheel.OnCommandSelected += ExecuteWheelCommand;
    }

    void OnDisable()
    {
        commandWheel.OnCommandSelected -= ExecuteWheelCommand;
    }
    void ExecuteWheelCommand(commandType type)
    {
        if (selectedUnits == null) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        foreach (var unit in selectedUnits)
        {
            if (unit == null) continue;
            switch (type)
            {
                case commandType.follow: new FollowCommand(unit, player).Execute(); break;
                case commandType.attack: new AttackCommand(unit).Execute(); break;
                case commandType.move:   /* not implemented yet */ break;
                case commandType.defend: /* not implemented yet */ break;
            }
        }
    }



    public GameObject[] selectUnitWithType(squadType type)
    {
        List<GameObject> unitsOfType = new List<GameObject>();
        allUnits = GameObject.FindGameObjectsWithTag("Unit");
        foreach (var item in allUnits)
        {
            //add item to selectedUnits
            if (item.GetComponent<UnitControl>().squadType == type)
            {
                unitsOfType.Add(item);
                Debug.Log("Selected unit: " + item.name + " of type: " + type);
            }
        }
        return unitsOfType.ToArray();
    }

    void Update()
    {
        fillSelectedUnitsFromInput(playerInputHandler.GetSelectUnitTypeInput());
        executeCommand(playerInputHandler.GetCommandInput());

    }

    void fillSelectedUnitsFromInput(int selectInput)
    {
        if (selectInput == 1)
        {
            selectedUnits = null;
            selectedUnits = selectUnitWithType(squadType.typeA);
        }
        else if (selectInput == 2)
        {
            selectedUnits = null;

            selectedUnits = selectUnitWithType(squadType.typeB);
        }
        else if (selectInput == 3)
        {
            selectedUnits = null;
            selectedUnits = selectUnitWithType(squadType.typeC);
        }
    }

    void executeCommand(string commandType)
    {
        if (selectedUnits == null) return;

        if (commandType == "F")
        {
            foreach (var item in selectedUnits)
            {
                //follow the player
                FollowCommand followCommand = new FollowCommand(item, GameObject.FindGameObjectWithTag("Player"));
                followCommand.Execute();
            }
        }
        else if (commandType == "T")
        {
            foreach (var item in selectedUnits)
            {
                //move to the target position or attack the target
                AttackCommand attackCommand = new AttackCommand(item);
                attackCommand.Execute();
            }
        }
        else if (commandType == "H")
        {
            foreach (var item in selectedUnits)
            {
                //defend the current position
                Debug.Log("Executing defend command for: " + item.name);
            }
        }
    }

    public GameObject[] GetSelectedUnits()
    {
        return selectedUnits;
    }

}
