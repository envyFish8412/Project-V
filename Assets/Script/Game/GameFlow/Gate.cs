using UnityEngine;

/// A locked gate is untagged so units ignore it; combat gates use the "Enemy" tag after unlocking; console-operated gates remain untagged.
[RequireComponent(typeof(HealthAndDamage))]
public class Gate : MonoBehaviour
{
    [SerializeField] private bool attackableWhenUnlocked = true;
    public bool IsBreakable { get; private set; }
    internal bool CanTakeCombatDamage => IsBreakable && attackableWhenUnlocked;
    public HealthAndDamage Health { get; private set; }

    private void Awake()
    {
        Health = GetComponent<HealthAndDamage>();
        Health.SetMaxHealth(100);
        SetBreakable(false);
    }

    public void SetBreakable(bool breakable)
    {
        IsBreakable = breakable;
        gameObject.tag = breakable && attackableWhenUnlocked ? "Enemy" : "Untagged";
    }
}

