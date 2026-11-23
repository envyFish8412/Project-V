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

    [Header("Command Profiles (keyboard shortcuts)")]

    public CommandWheel commandWheel;
    void OnEnable()
    {
        commandWheel.OnCommandSelected += ExecuteWheelCommand;
    }

    void OnDisable()
    {
        commandWheel.OnCommandSelected -= ExecuteWheelCommand;
    }
    void ExecuteWheelCommand(CommandProfile profile)
    {
        Issue(profile);
    }

    void Issue(CommandProfile profile)
    {
        if (selectedUnits == null || profile == null) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Transform playerTransform = player != null ? player.transform : null;
        Vector3 aimPoint = GetAimPoint(playerTransform);

        foreach (var unit in selectedUnits)
        {
            if (unit == null) continue;
            if (unit.TryGetComponent<UnitControl>(out var control))
                control.ApplyOrder(UnitOrder.Create(profile, unit.transform, aimPoint, playerTransform));
        }
    }

    // World point under the screen centre; falls back to the player's position
    Vector3 GetAimPoint(Transform player)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 200f)) return hit.point;
        }
        return player != null ? player.position : Vector3.zero;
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


    public GameObject[] GetSelectedUnits()
    {
        return selectedUnits;
    }

}
