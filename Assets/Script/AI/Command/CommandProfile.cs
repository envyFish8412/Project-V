/***
Author: Xinyu Lin
Explain: Data-driven squad command.
Every command (Attack / Follow / Hold / Retreat) is the same behaviour
with different parameters: an anchor point plus a leash around it.
***/

using UnityEngine;

public enum CommandAnchor
{
    AimPoint,
    Player,
    CurrentPosition
}

[CreateAssetMenu(fileName = "CommandProfile", menuName = "Scriptable Objects/CommandProfile")]
public class CommandProfile : ScriptableObject
{
    [Header("Display")]
    public string displayName = "Command";
    public Sprite icon;

    [Header("Anchor")]
    [Tooltip("Where the unit's anchor is placed when this command is issued")]
    public CommandAnchor anchor = CommandAnchor.CurrentPosition;

    [Header("Engagement")]
    [Tooltip("Enemies within this distance of the ANCHOR can be targeted")]
    [Min(0f)] public float searchRange = 15f;
    [Tooltip("Max distance the unit may stray from the anchor while chasing; beyond this it drops the target and returns")]
    [Min(0f)] public float leash = 20f;
    [Tooltip("If true, the unit never engages and only moves to the anchor")]
    public bool ignoreEnemies;

    [Header("Idle")]
    [Tooltip("Wander radius around the unit's slot while idle; 0 keeps it in place")]
    [Min(0f)] public float wanderRadius = 3f;
    [Tooltip("Random pause (min, max) in seconds between wander moves")]
    public Vector2 wanderPause = new Vector2(1.5f, 4f);

}

/// <summary>
/// Runtime instance of a command given to one unit. The profile is shared data;
/// this holds the per-unit values resolved at the moment the command was issued.
/// </summary>
public struct UnitOrder
{
    public CommandProfile profile;
    public Vector3 point;      // fixed anchor (AimPoint / CurrentPosition)
    public Transform follow;   // moving anchor (Player)

    public static UnitOrder Create(CommandProfile profile, Transform unit, Vector3 aimPoint, Transform player)
    {
        UnitOrder order = new UnitOrder { profile = profile };
        switch (profile.anchor)
        {
            case CommandAnchor.AimPoint: order.point = aimPoint; break;
            case CommandAnchor.Player: order.follow = player; break;
            case CommandAnchor.CurrentPosition: order.point = unit.position; break;
        }
        return order;
    }

    public Vector3 Anchor => follow != null ? follow.position : point;
}
