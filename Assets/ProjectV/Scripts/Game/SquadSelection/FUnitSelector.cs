/***
Author: Xinyu Lin
Explain:


***/


using System;
using System.Collections.Generic;
using Unity.FPS.Gameplay;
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

    squadType? selectedType; // null = all squad units

    void Start()
    {
        RefreshLabel();
    }

    void OnEnable()
    {
        if (commandWheel == null)
            commandWheel = FindAnyObjectByType<CommandWheel>(FindObjectsInactive.Include);
        if (commandWheel != null)
            commandWheel.OnCommandSelected += ExecuteWheelCommand;
    }

    void OnDisable()
    {
        if (commandWheel != null)
            commandWheel.OnCommandSelected -= ExecuteWheelCommand;
    }
    void ExecuteWheelCommand(CommandProfile profile)
    {
        Issue(profile);
    }

    void Issue(CommandProfile profile)
    {
        if (profile == null) return;

        // Re-query so units spawned after the selection are included
        if (selectedType.HasValue) selectedUnits = selectUnitWithType(selectedType.Value);
        GameObject[] units = selectedType.HasValue ? selectedUnits : GameObject.FindGameObjectsWithTag("Unit");

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Transform playerTransform = player != null ? player.transform : null;
        Vector3 aimPoint = GetAimPoint(playerTransform);

        foreach (var unit in units)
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
            if (item.GetComponent<UnitControl>().squadType == type)
                unitsOfType.Add(item);
        }
        return unitsOfType.ToArray();
    }

    void Update()
    {
        fillSelectedUnitsFromInput(playerInputHandler.GetSelectSquadInput());

    }

    void fillSelectedUnitsFromInput(int selectInput)
    {
        if (selectInput < 1 || selectInput > 3) return;
        squadType type = (squadType)(selectInput - 1);

        // Pressing the active squad's key again returns to all units
        if (selectedType == type)
        {
            selectedType = null;
            selectedUnits = null;
        }
        else
        {
            selectedType = type;
            selectedUnits = selectUnitWithType(type);
        }
        RefreshLabel();
    }

    void RefreshLabel()
    {
        if (commandWheel == null) return;
        commandWheel.SetTargetLabel(selectedType.HasValue
            ? "Squad " + (char)('A' + (int)selectedType.Value)
            : "All Units");
    }


    public GameObject[] GetSelectedUnits()
    {
        return selectedUnits;
    }

}
