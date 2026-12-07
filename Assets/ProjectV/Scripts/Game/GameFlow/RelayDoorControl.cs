using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class RelayDoorControl : MonoBehaviour
{
    [SerializeField] Gate gate;
    [SerializeField] LevelFlowManager flow;
    [SerializeField] Transform player;
    [SerializeField] Renderer lamp;
    [SerializeField] TMP_Text status;
    [SerializeField, Min(0)] int zoneIndex;
    [SerializeField, Min(.5f)] float useDistance = 2.6f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly Color LockedColor = new Color(1f,.37f,.13f);
    static readonly Color ReadyColor = new Color(.17f,1f,.72f);
    MaterialPropertyBlock color;
    TutorialPracticeRange tutorial;
    bool opening;
    bool completed;
    int lastState = -1;

    public bool IsReady => !opening && !completed && gate != null && gate.IsBreakable &&
        flow != null && flow.State == LevelFlowManager.GameState.Playing && flow.ZoneIndex == zoneIndex &&
        (tutorial == null || tutorial.AllowsDoor(zoneIndex));

    void Awake() { color = new MaterialPropertyBlock(); if (flow != null) tutorial = flow.GetComponent<TutorialPracticeRange>(); }

    void Update()
    {
        int state = completed ? 3 : opening ? 2 : IsReady ? 1 : 0;
        if (lastState != state)
        {
            lastState = state;
            if (status != null)
                status.text = state == 3 ? "OPEN" : state == 2 ? "OPENING" : state == 1 ? "[E] OPEN GATE" : "CLEAR THE AREA";
            if (lamp != null)
            {
                lamp.GetPropertyBlock(color);
                color.SetColor(BaseColor, state == 0 ? LockedColor : ReadyColor);
                lamp.SetPropertyBlock(color);
            }
        }
        if (player != null && Keyboard.current?.eKey.wasPressedThisFrame == true)
            TryActivate(player);
    }

    public bool TryActivate(Transform user)
    {
        if (user == null || user != player || !IsReady ||
            (user.position - transform.position).sqrMagnitude > useDistance * useDistance)
            return false;

        opening = true;
        StartCoroutine(LiftAndOpen());
        return true;
    }

    IEnumerator LiftAndOpen()
    {
        Vector3 start = gate.transform.position;
        float time = 0f;
        const float duration = .7f;
        while (gate != null && time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / duration));
            gate.transform.position = start + Vector3.up * (3.55f * t);
            yield return null;
        }
        completed = true;
        if (gate != null)
            gate.Health.CompleteControlledGate(gate);
    }
}
