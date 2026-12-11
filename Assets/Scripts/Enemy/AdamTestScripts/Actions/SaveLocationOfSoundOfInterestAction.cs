using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SaveLocationOfSoundOfInterest", story: "[SoundOfInterest] set to [CluePt]", category: "Action", id: "fbf294d5178877e1e5b83cb2bdaa53e8")]
public partial class SaveLocationOfSoundOfInterestAction : Action
{
    [SerializeReference] public BlackboardVariable<bool> SoundOfInterest;
    [SerializeReference] public BlackboardVariable<Transform> CluePt;
    [SerializeReference] public BlackboardVariable<bool> GeistInPoweredZone;

    GeistDirectorBrain brain;

    protected override Status OnStart()
    {
        brain = GameObject.GetComponent<GeistDirectorBrain>();
        if (brain == null) return Status.Failure;

        if (SoundOfInterest != null && SoundOfInterest.Value == true && !GeistInPoweredZone.Value)
        {
            // already saved this one: don't redo the work or the telemetry
            if (CluePt.Value == brain.SoundMarker) return Status.Success;

            Debug.Log("Sound of interest being set as clue pt");
            GeistTelemetry.Cause(CauseType.Sound);
            CluePt.Value = brain.SoundMarker;
            return Status.Success;
        }
        return Status.Failure;
    }
}

