using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "CluePtIdle", story: "[CluePt] Idle", category: "Action", id: "26a9c7afe015ee4c4571f40b6e1210ae")]
public partial class CluePtIdleAction : Action
{
    [SerializeReference] public BlackboardVariable<Transform> CluePt;
    [SerializeReference] public BlackboardVariable<float> ClueIdleDuration;
    [SerializeReference] public BlackboardVariable<bool> UsingSense;
    [SerializeReference] public BlackboardVariable<bool> SoundOfInterest;

    private float elapsed;

    protected override Status OnStart()
    {
        elapsed = 0f;
        if (CluePt == null || CluePt.Value == null)
        {
            Debug.LogError("CluePt is not set or is null.");
            return Status.Failure;
        }
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if(UsingSense.Value)
        {
            if (SoundOfInterest.Value)
            {
                Debug.Log("Sound of interest detected, playing sound of interest animation or logic.");
            }
                // Play sound of interest animation or logic here
        }

        // Play sound of interest animation or logic here
        elapsed += Time.deltaTime;
        if (elapsed < ClueIdleDuration.Value)
            return Status.Running;

        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

