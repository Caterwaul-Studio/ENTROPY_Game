using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "SoundOfInterestPlayed", story: "[SoundOfInterest] ?", category: "Conditions", id: "9966ae7f282d0106b4cc58da1eea6cc4")]
public partial class SoundOfInterestPlayedCondition : Condition
{
    [SerializeReference] public BlackboardVariable<bool> SoundOfInterest;
    public override bool IsTrue()
    {
        GeistDirectorBrain brain = GameObject.GetComponent<GeistDirectorBrain>();
        if (brain == null || SoundOfInterest == null) return false;

        (bool heard, AudioSource clue) = brain.CheckForSoundOfInterest(brain.GetPotentialSoundsOfInterest());
        SoundOfInterest.Value = heard;
        return heard;
    }

}
