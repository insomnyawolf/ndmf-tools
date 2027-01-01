using Inso.Core;
using UnityEngine;

namespace Inso.AvatarSetup
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Inso Tools/Move Components To")]
    [InsoHeader("Move Components To", Description = "Moves the components on this object to another one while building")]
    [InsoExperimental]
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
}
