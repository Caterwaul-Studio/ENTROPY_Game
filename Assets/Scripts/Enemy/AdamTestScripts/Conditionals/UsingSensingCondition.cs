using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "UsingSensing", story: "[UsingSense] ?", category: "Conditions", id: "f68ff65aec52c9149c2713c36d392adb")]
public partial class UsingSensingCondition : Condition
{
    [SerializeReference] public BlackboardVariable<bool> UsingSense;

    public override bool IsTrue()
    {
        return UsingSense != null && UsingSense.Value;
    }
}
