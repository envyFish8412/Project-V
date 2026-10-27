using UnityEngine;

public interface ICommand
{
    void Execute();
}

public class MoveCommand : ICommand
{
    private GameObject unit;
    private Vector3 destination;

    public MoveCommand(GameObject unit, Vector3 destination)
    {
        this.unit = unit;
        this.destination = destination;
    }

    public void Execute()
    {
        UnitControl unitControl = unit.GetComponent<UnitControl>();
        if (unitControl != null)
        {
            unitControl.MoveTo(destination);
        }
    }
}

public class FollowCommand : ICommand
{
    private GameObject unit;
    private GameObject followTarget;

    public FollowCommand(GameObject unit, GameObject followTarget)
    {
        this.unit = unit;
        this.followTarget = followTarget;
    }

    public void Execute()
    {
        UnitControl unitControl = unit.GetComponent<UnitControl>();
        if (unitControl != null && followTarget != null)
        {
            unitControl.followTarget(followTarget);
        }
    }
}
