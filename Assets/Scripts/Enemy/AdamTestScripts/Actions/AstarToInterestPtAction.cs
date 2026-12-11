using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "AstarToInterestPt", story: "Calc A* To [InterestPt]", category: "Action", id: "4c2b5a9f79277b7653dde23916d03336")]
public partial class AstarToInterestPtAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> InterestPt;
    [SerializeReference] public BlackboardVariable<bool> NewInterestPt;
    [SerializeReference] public BlackboardVariable<bool> GeistAtInterstPt;

    protected override Status OnStart()
    {
        if (GeistAtInterstPt.Value == true)
            return Status.Success;

        GeistDirectorBrain brain = GameObject.GetComponentInParent<GeistDirectorBrain>();
        if(brain == null || InterestPt.Value == null)
        {
            Debug.LogError("Geist brain null");
            return Status.Failure;
        }
        if (brain.PathTarget == InterestPt.Value && brain.Path.Count > 0)
        {
            NewInterestPt.Value = false;
            //Debug.Log($"[AOE] f{Time.frameCount} A* KEEP existing path");
            return Status.Success;
        }

        //Debug.Log($"[AOE] f{Time.frameCount} A* START target={InterestPt.Value.name} path={brain.Path.Count}");

        // Interest pt may be waypoint itself, something near one
        Waypoint goal = InterestPt.Value.GetComponent<Waypoint>();
        if(goal == null) goal = brain.FindClosestWaypoint(InterestPt.Value.transform.position);

        Waypoint start = brain.CurrentWaypoint != null
            ? brain.CurrentWaypoint : brain.FindClosestWaypoint(brain.transform.position);

        brain.Path = brain.FindPath(start, goal);
        brain.PathTarget = InterestPt.Value.transform;
        NewInterestPt.Value = false;

        //Debug.Log($"[AOE] f{Time.frameCount} A* RESULT {(start != null ? start.name : "NULL")} -> {(goal != null ? goal.name : "NULL")}, path={brain.Path.Count}");

        //Empty path with a different goal means unreachable
        if (brain.Path.Count == 0 && start != goal)
        {
            Debug.LogWarning($"[AOE] f{Time.frameCount} A* FAIL: no route");
            return Status.Failure;
        }
        return Status.Success;

    }  
}

