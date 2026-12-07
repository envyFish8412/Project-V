/*
Author: Xinyu Lin
Inspiration: https://www.youtube.com/watch?v=MRdQyrpflB4

This code is highly different than the inspiration tutorial (It might look like the same)
The code adjust the wheel by the item list while in tutorial, the wheel capacity was set. 
*/

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Unity.FPS.Gameplay;
public class CommandWheel : MonoBehaviour
{
    public CommandProfile[] commandList;
    public Image imagePrefab;
    public RectTransform wheelRoot;
    public PlayerInputHandler input;

    [Header("Size")]
    [Tooltip("On-screen scale of the wheel. The HUD canvas reference is 960x540 (Project V was 1930x1080), so 0.5 matches the original look")]
    public float wheelScale = 0.5f;

    [Header("Selection")]
    public float deadZone = 30f;
    public float maxRadius = 100f;
    public Color normalColor = Color.white;
    public Color highlightColor = Color.yellow;


    [Header("Command Visual")]
    public TextMeshProUGUI tmp;
    [Tooltip("Shows which units the command will be issued to")]
    public TextMeshProUGUI targetText;
    public Image commandImage1;
    public Image commandImage2;
    public Image commandImage3;


    [Header("Virtual Cursor Visual")]
    public RectTransform cursorDot;
    [Tooltip("Optional: line from the center to the cursor. Pivot must be (0.5, 0)")]
    public RectTransform cursorLine;
    [Tooltip("How many screen pixels maxRadius maps to")]
    public float visualRadius = 120f;
    public Color cursorActiveColor = Color.red;
    public Color cursorIdleColor = new Color(1f, 1f, 1f, 0.5f);

    public event Action<CommandProfile> OnCommandSelected;

    readonly List<Image> commandImages = new List<Image>();
    Vector2 virtualCursor;
    int selectedIndex = -1;
    bool isOpen;

    void Start()
    {
        InitiateCommandWheels();

        if (cursorLine) cursorLine.SetAsLastSibling();
        if (cursorDot) cursorDot.SetAsLastSibling();

        wheelRoot.gameObject.SetActive(false);
        tmp.text = "Empty";
        if (targetText) targetText.gameObject.SetActive(false);
    }

    public void SetTargetLabel(string label)
    {
        if (targetText) targetText.text = label;
    }

    void Update()
    {
        bool held = input.GetWheelInputHeld();

        if (held && !isOpen) Open();
        else if (!held && isOpen) Close();

        if (!isOpen) return;

        virtualCursor += input.GetWheelCursorInput();
        virtualCursor = Vector2.ClampMagnitude(virtualCursor, maxRadius);
        UpdateCursorVisual();

        int index = GetIndex(virtualCursor);

        if (index != selectedIndex)
        {
            SetHighlight(selectedIndex, false);
            selectedIndex = index;
            SetHighlight(selectedIndex, true);
            tmp.text = selectedIndex == -1 ? "Empty" : commandList[selectedIndex].displayName;
        }
    }

    void Open()
    {
        isOpen = true;
        virtualCursor = Vector2.zero;
        selectedIndex = -1;
        tmp.text = "Empty";

        //open wheel and give animation 
        wheelRoot.gameObject.SetActive(true);
        wheelRoot.localScale = Vector3.one * 0.8f * wheelScale;
        wheelRoot.DOScale(wheelScale, 0.15f);

        CanvasGroup group = wheelRoot.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.DOFade(1f, 0.15f);


        tmp.gameObject.SetActive(true);
        if (targetText) targetText.gameObject.SetActive(true);
        cursorDot.gameObject.SetActive(true);
        UpdateCursorVisual();
        input.LookLocked = true;
    }


    void UpdateCursorVisual()
    {
        float scale = maxRadius > 0f ? visualRadius / maxRadius : 1f;
        Vector2 pos = virtualCursor * scale;
        bool inDeadZone = virtualCursor.magnitude < deadZone;

        if (cursorDot)
        {
            cursorDot.anchoredPosition = pos;
            Image dotImage = cursorDot.GetComponent<Image>();
            if (dotImage) dotImage.color = inDeadZone ? cursorIdleColor : cursorActiveColor;
        }

        if (cursorLine)
        {
            cursorLine.anchoredPosition = Vector2.zero;
            cursorLine.sizeDelta = new Vector2(cursorLine.sizeDelta.x, pos.magnitude);
            // Same angle convention as GetIndex: 0° is straight up, clockwise is positive
            float angle = Mathf.Atan2(virtualCursor.x, virtualCursor.y) * Mathf.Rad2Deg;
            cursorLine.localRotation = Quaternion.Euler(0, 0, -angle);
        }
    }

    void Close()
    {
        isOpen = false;
        wheelRoot.gameObject.SetActive(false);
        input.LookLocked = false;
        tmp.gameObject.SetActive(false);
        if (targetText) targetText.gameObject.SetActive(false);
        if (selectedIndex != -1) OnCommandSelected?.Invoke(commandList[selectedIndex]);
        SetHighlight(selectedIndex, false);
        selectedIndex = -1;
    }

    int GetIndex(Vector2 cursor)
    {
        if (cursor.magnitude < deadZone) return -1;

        float angle = Mathf.Atan2(cursor.x, cursor.y) * Mathf.Rad2Deg;
        if (angle < 0) angle += 360f;
        float sliceAngle = 360f / commandList.Length;
        return Mathf.FloorToInt(angle / sliceAngle) % commandList.Length;
    }

    void SetHighlight(int index, bool on)
    {
        if (index < 0) return;
        commandImages[index].color = on ? highlightColor : normalColor;
        commandImages[index].rectTransform.DOScale(on ? 1.02f : 1f, 0.1f);
    }

    void InitiateCommandWheels()
    {
        float angle = 360f / commandList.Length;

        for (int i = 0; i < commandList.Length; i++)
        {
            Image img = Instantiate(imagePrefab, wheelRoot);
            img.rectTransform.anchoredPosition = Vector2.zero;
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, -angle * i);
            img.SetNativeSize();
            img.fillAmount = 1f / commandList.Length;
            img.gameObject.name = commandList[i].displayName;
            img.gameObject.SetActive(true);
            commandImages.Add(img);
        }
    }
}