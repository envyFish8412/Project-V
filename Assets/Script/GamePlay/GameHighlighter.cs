/*
Author: Xinyu Lin 

Shader Graph Outline Reference:
https://www.reddit.com/r/Unity3D/comments/19b69oo/making_an_outline_with_shader_graph_gaps_on/
*/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameHighlighter : MonoBehaviour
{
    public FUnitSelector selector;
    GameObject[] previousObject;
    GameObject[] currentSelectedUnits;
    public Material OutlineMat;
    void Update()
    {
        currentSelectedUnits = selector.GetSelectedUnits();
        if (currentSelectedUnits == previousObject) return;

        if (previousObject != null)
        {
            foreach (var prevItem in previousObject)
            {
                if (currentSelectedUnits == null ||
                    System.Array.IndexOf(currentSelectedUnits, prevItem) < 0)
                {
                    removeHighlight(prevItem);
                }
            }
        }


        if (currentSelectedUnits != null)
        {
            foreach (var item in currentSelectedUnits)
            {
                if (item != null) giveHighlight(item);
            }
        }
        previousObject = currentSelectedUnits;

    }

    void giveHighlight(GameObject unit)
    {
        foreach (var r in unit.GetComponentsInChildren<Renderer>())
        {
            var mats = new List<Material>(r.sharedMaterials);
            if (!mats.Contains(OutlineMat))
            {
                mats.Add(OutlineMat);
                r.sharedMaterials = mats.ToArray();
            }
        }
    }

    void removeHighlight(GameObject unit)
    {
        if (unit == null) return;
        foreach (var r in unit.GetComponentsInChildren<Renderer>())
        {
            var mats = new List<Material>(r.sharedMaterials);
            if (mats.Remove(OutlineMat))
                r.sharedMaterials = mats.ToArray();
        }
    }
}
