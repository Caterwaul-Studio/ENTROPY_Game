using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SaveLocationOfSoundOfInterest", story: "SoundofInterest set to [CluePt]", category: "Action", id: "fbf294d5178877e1e5b83cb2bdaa53e8")]
public partial class SaveLocationOfSoundOfInterestAction : Action
{
    [SerializeReference] public BlackboardVariable<Transform> CluePt;
    [SerializeReference] public BlackboardVariable<bool> SoundOfInterest;
    [SerializeReference] public BlackboardVariable<bool> GeistInPoweredZone;
    GeistDirectorBrain brain;

    protected override Status OnStart()
    {
        brain = GameObject.GetComponent<GeistDirectorBrain>();
        if (brain == null) return Status.Failure;

        if (SoundOfInterest != null && SoundOfInterest.Value == true && !GeistInPoweredZone)
        {
            Debug.Log("Sound of interest being set as clue pt");
            CluePt.Value = brain.playerAudioSource.transform;
            return Status.Success;
        }    
        return Status.Failure;
    }
}

