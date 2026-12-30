using UnityEngine;

[ExecuteInEditMode]
[DisallowMultipleComponent]
[AddComponentMenu("Inso/Move Components To")]
[InsoHeader("Move Components To", Description = "Moves the components on this object to another one while building")]
[HelpURL("")]
public class MoveComponentsTo : BoneReferenceComponent
{
    [field: SerializeField]
    public MoveComponentsMode Mode { get; set; } = MoveComponentsMode.Append;
}

public enum MoveComponentsMode
{
    Append,
    TryReplace,
}