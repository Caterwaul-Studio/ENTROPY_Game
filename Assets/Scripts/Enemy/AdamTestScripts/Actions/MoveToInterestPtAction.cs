using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "MoveToInterestPt", story: "[Geist] Moves to [InterestPt]", category: "Action", id: "a8de3613a89fbe9b4637ff820e83fa86")]
public partial class MoveToInterestPtAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Geist;
    [SerializeReference] public BlackboardVariable<Transform> InterestPt;
    [SerializeReference] public BlackboardVariable<Transform> CluePt;
    [SerializeReference] public BlackboardVariable<bool> NewInterestPt;
    [SerializeReference] public BlackboardVariable<bool> PlayerInAOE;
    [SerializeReference] public BlackboardVariable<bool> NewPlayerInAOE;
    [SerializeReference] public BlackboardVariable<bool> PlayerInLOS;
    [SerializeReference] public BlackboardVariable<bool> UseSensing;
    [SerializeReference] public BlackboardVariable<bool> SoundOfInterest;
    [SerializeReference] public BlackboardVariable<bool> GeistAtInterestPt;
    [SerializeReference] public BlackboardVariable<bool> GeistInPoweredZone;

    private GeistDirectorBrain brain;

    protected override Status OnStart()
    {
        GameObject geistObj = Geist.Value != null ? Geist.Value : GameObject;
        brain = geistObj.GetComponent<GeistDirectorBrain>();
        if(brain == null)
        {
            Debug.LogError("GeistDirectorBrain component not found on the Geist GameObject.");
            return Status.Failure;
        }
        if (brain.Path.Count == 0) return Status.Failure; // no route, don't claim arrival
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        //player detected in AOE for first time, bail out of this path
        if ((PlayerInAOE != null && PlayerInAOE.Value && NewPlayerInAOE.Value == false && !GeistInPoweredZone.Value) ||
            (UseSensing != null && UseSensing.Value && SoundOfInterest != null && SoundOfInterest.Value))
        {
            Debug.Log("GeistInterupted");
            NewPlayerInAOE.Value = true;
            Debug.Log($"Geist Bailing current path &  AOETriggered {NewPlayerInAOE.Value}");
            //clear the path
            brain.Path.Clear();
            return Status.Failure;
        }

        //Debug.Log("Geist moving on current path");
        bool done = brain.Step(brain.moveSpeed);
        if (done)
        {
            Debug.Log($"Move DONE. Before set: {GeistAtInterestPt.Value}");
            brain.Path.Clear();
            NewInterestPt.Value = false;
            NewPlayerInAOE.Value = false;
            GeistAtInterestPt.Value = true;
            if(GeistInPoweredZone.Value)
            {
                brain.ClearLastKnownPlayerPos(); // one shot: don't re-investigate the same spot
                CluePt.Value = null; //clear the clue point;
                GeistInPoweredZone.Value = false;
            }
            Debug.Log($"After set: {GeistAtInterestPt.Value}");
            return Status.Success;
        }

        if (PlayerInLOS != null && PlayerInLOS.Value && !GeistInPoweredZone.Value)
        {
            Debug.Log("LOS triggered");
            Debug.Log($"Geist Bailing current path &  LOSTriggered {PlayerInLOS.Value}");
            //clear the path
            brain.Path.Clear();
            return Status.Failure;
        }
        //Debug.Log($"AOETriggered {NewPlayerInAOE.Value}");
        //if(done) Debug.Log($"[AOE] f{Time.frameCount} Move DONE");
        GeistAtInterestPt.Value = false;
        return Status.Running;
    }

    protected override void OnEnd()
    {
        brain = null;
        //NewPlayerInAOE.Value = false;
    }
}

