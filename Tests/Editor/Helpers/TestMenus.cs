using System.Linq;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;
using Control = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control;
using Parameter = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.Parameter;

namespace Inso.Tests
{
    internal static class TestMenus
    {
        public static VRCExpressionsMenu WithToggles(params string[] parameters)
        {
            var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();

            menu.controls = parameters.Select(parameter => Toggle(parameter)).ToList();

            return menu;
        }

        /// <summary>The same, but its first entry opens the menu itself.</summary>
        public static VRCExpressionsMenu InsideItself(params string[] parameters)
        {
            var menu = WithToggles(parameters);

            menu.controls.Insert(0, new Control { name = "Self", type = Control.ControlType.SubMenu, subMenu = menu });

            return menu;
        }

        public static Control Toggle(string parameter, float value = 1)
        {
            return new Control
            {
                name = parameter,
                type = Control.ControlType.Toggle,
                parameter = new Control.Parameter { name = parameter },
                value = value,
            };
        }

        public static VRCExpressionParameters Parameters(params string[] names)
        {
            var list = ScriptableObject.CreateInstance<VRCExpressionParameters>();

            list.parameters = names.Select(name => new Parameter { name = name }).ToArray();

            return list;
        }

        public static string[] Names(VRCExpressionsMenu menu) => menu.controls.Select(control => control.name).ToArray();
    }
}
