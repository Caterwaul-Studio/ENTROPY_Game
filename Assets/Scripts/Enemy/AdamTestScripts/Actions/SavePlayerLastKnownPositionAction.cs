using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SavePlayerLastKnownPosition", story: "[LastKnownPlayerPos] as [CluePt]", category: "Action", id: "c2f6fbe57fbc6a54337ef8535c216543")]
public partial class SavePlayerLastKnownPositionAction : Action
{
    [SerializeReference] public BlackboardVariable<Transform> CluePt;
    [SerializeReference] public BlackboardVariable<Transform> LastKnownPlayerPos;
    [SerializeReference] public BlackboardVariable<bool> GeistInPoweredZone;

    protected override Status OnStart()
    {
        GeistDirectorBrain brain = GameObject.GetComponent<GeistDirectorBrain>();
        if (brain == null) return Status.Failure;

        if (brain.PlayerInLOS(out bool blinded) == false && LastKnownPlayerPos.Value != null && !GeistInPoweredZone.Value)
        {
            CluePt.Value = LastKnownPlayerPos.Value;
            Debug.Log("Geist going to last known player Pos");
            GeistTelemetry.Cause(CauseType.LastKnownPos);
            return Status.Success;
        }

        return Status.Failure;
    }
}

