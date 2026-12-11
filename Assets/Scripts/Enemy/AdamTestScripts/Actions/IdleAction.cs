using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Idle", story: "Idle for [Duration] seconds", category: "Action", id: "f251a639930022e41b430b623ff2028a")]
public partial class IdleAction : Action
{
    [SerializeReference] public BlackboardVariable<float> Duration;
    [SerializeReference] public BlackboardVariable<bool> GeistAtInterestPt;
    [SerializeReference] public BlackboardVariable<bool> NewInterestPt;
    [SerializeReference] public BlackboardVariable<Transform> InterestPt;

    private float elapsed;

    protected override Status OnStart()
    {
        elapsed = 0f;
        return (Duration == null || Duration.Value <= 0f) ? Status.Success : Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (GeistAtInterestPt)
        {
            elapsed += Time.deltaTime;
            if (elapsed < Duration.Value)
                return Status.Running;

            GeistAtInterestPt.Value = false;
            Debug.Log($"Elapsed idle time:{elapsed} and bool {GeistAtInterestPt.Value}");
            elapsed = 0f;
            return Status.Success;
        }
        return Status.Failure;
    }
}

