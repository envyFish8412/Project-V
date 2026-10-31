/***
Author: Xinyu Lin
Explain: Not in use yet


***/
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using Unity.Collections;
using UnityEngine;

public class FUnitSelector : MonoBehaviour
{
    GameObject[] selected;

    public GameObject[] selectUnitWithType(squadType type)
    {
        List<GameObject> unitsOfType = new List<GameObject>();
        selected = GameObject.FindGameObjectsWithTag("Unit");
        foreach (var item in selected)
        {
            FriendlyUnitControl FControl = item.GetComponent<FriendlyUnitControl>();
            if (FControl != null || FControl.type == type)
            {
                unitsOfType.Add(item);
            }
        }
        return unitsOfType.ToArray();
    }
}
