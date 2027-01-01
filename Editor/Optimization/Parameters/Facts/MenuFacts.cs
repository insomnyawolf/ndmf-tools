using Inso.AvatarCommon;
using VRC.SDK3.Avatars.ScriptableObjects;
using ControlType = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.ControlType;

namespace Inso.Optimization
{
    internal static class MenuFacts
    {
        /// <param name="menu">can be null.</param>
        public static void Collect(AvatarFacts facts, VRCExpressionsMenu menu)
        {
            foreach (var control in MenuParameters.Controls(menu))
            {
                // Buttons, toggles, submenus and puppets all set this one while they are active
                if (facts.TryGet(control.parameter?.name, out var main))
                {
                    main.AddValue(control.value);
                }

                CollectPuppet(facts, control);
            }
        }

        private static void CollectPuppet(AvatarFacts facts, VRCExpressionsMenu.Control control)
        {
            if (control.subParameters == null) return;

            // Only the two axis puppet has directions that go below 0
            var lowest = control.type == ControlType.TwoAxisPuppet ? -1 : 0;

            foreach (var parameter in control.subParameters)
            {
                if (facts.TryGet(parameter?.name, out var axis))
                {
                    axis.AddRange(lowest, 1);
                }
            }
        }
    }
}
