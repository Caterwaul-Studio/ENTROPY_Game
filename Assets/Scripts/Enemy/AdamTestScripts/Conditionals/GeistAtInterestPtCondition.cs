using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "GeistAtInterestPt", story: "[GeistAtInterestPt] ?", category: "Conditions", id: "4450ac8004ce41da7c2ea4480fe072a7")]
public partial class GeistAtInterestPtCondition : Condition
{
    [SerializeReference] public BlackboardVariable<bool> GeistAtInterestPt;

    public override bool IsTrue()
    {
        //Debug.Log($"at interest point bool {GeistAtInterestPt.Value}");
        if (GeistAtInterestPt.Value)
            return true;
        return false;
    }
}
