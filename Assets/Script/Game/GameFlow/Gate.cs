using UnityEngine;

/// A locked gate is untagged so units ignore it; once breakable it is tagged "Enemy" so the squad attacks it.
[RequireComponent(typeof(HealthAndDamage))]
public class Gate : MonoBehaviour
{
    public bool IsBreakable { get; private set; }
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
        gameObject.tag = breakable ? "Enemy" : "Untagged";
    }
}
