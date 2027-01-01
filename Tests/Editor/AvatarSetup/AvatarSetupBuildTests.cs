using System.Linq;
using Inso.AvatarSetup;
using Inso.Core;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEngine;
using Control = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control;

namespace Inso.Tests.AvatarSetup
{
    public class AvatarSetupBuildTests : AvatarTest
    {
        [Test]
        public void ObjectIsPlacedAtTheViewpoint()
        {
            Avatar.ViewPosition = new Vector3(0, 1.5f, 0.1f);

            // Modular Avatar deletes empty objects, so this one needs something in it
            var view = AddChildWith<AudioSource>("View").transform;
            var component = view.gameObject.AddComponent<PlaceAtViewpoint>();

            Build();

            Assert.AreEqual(Avatar.ViewPosition, view.position);
            Assert.IsTrue(component == null);
        }

        [Test]
        public void ComponentsAreMoved()
        {
            var goal = AddChild("Goal");
            var mover = AddChildWith<AudioSource>("Mover").gameObject;

            mover.AddComponent<MoveComponentsTo>().SubPath = "Goal";
            Build();

            Assert.AreSame(goal, Root.GetComponentInChildren<AudioSource>().gameObject);
        }

        [Test]
        public void MissingTargetWarnsAndKeepsTheComponents()
        {
            var mover = AddChildWith<AudioSource>("Mover").gameObject;

            mover.AddComponent<MoveComponentsTo>().SubPath = "Nowhere";
            AddChildWith<DynamicMenuInstallTarget>("Menu").SubPath = "Nowhere";

            var warnings = ErrorReport.CaptureErrors(Build)
                .Select(error => error.TheError)
                .OfType<MissingTargetWarning>()
                .Select(warning => warning.FormatDetails())
                .ToArray();

            Assert.AreEqual(2, warnings.Length);
            StringAssert.Contains("'Mover' was skipped because 'Nowhere' wasn't found in the avatar", warnings[0]);
            Assert.IsNotNull(mover.GetComponent<AudioSource>());
        }

        [Test]
        public void MenuIsInstalledAtTheTarget()
        {
            AddToggle(AddChildWith<ModularAvatarMenuInstaller>("System").gameObject);

            var place = CreateSubMenu();

            place.AddComponent<DynamicMenuInstallTarget>().SubPath = "System";
            Build();

            Assert.AreEqual(new[] { "Sub" }, TestMenus.Names(Avatar.expressionsMenu));
            Assert.AreEqual(new[] { "Before", "System", "After" }, TestMenus.Names(Avatar.expressionsMenu.controls[0].subMenu));
        }

        [Test]
        public void MenuStaysAtItsPlaceWithoutATarget()
        {
            AddToggle(AddChildWith<ModularAvatarMenuInstaller>("System").gameObject);

            var place = CreateSubMenu();

            place.AddComponent<DynamicMenuInstallTarget>().SubPath = "Nowhere";
            Build();

            CollectionAssert.AreEquivalent(new[] { "System", "Sub" }, TestMenus.Names(Avatar.expressionsMenu));
        }

        /// <summary>A submenu with two entries, and an object between them for the target.</summary>
        private GameObject CreateSubMenu()
        {
            Avatar.customExpressions = true;
            Avatar.expressionsMenu = TestMenus.WithToggles();
            Avatar.expressionParameters = TestMenus.Parameters();

            var subMenu = AddChildWith<ModularAvatarMenuInstaller>("Sub").gameObject;
            var item = subMenu.AddComponent<ModularAvatarMenuItem>();

            item.Control = new Control { name = "Sub", type = Control.ControlType.SubMenu, parameter = new Control.Parameter { name = "" } };
            item.MenuSource = SubmenuSource.Children;

            AddToggle(AddChild("Before", subMenu));

            var place = AddChild("Place", subMenu);

            AddToggle(AddChild("After", subMenu));

            return place;
        }

        private static void AddToggle(GameObject owner)
        {
            owner.AddComponent<ModularAvatarMenuItem>().Control = TestMenus.Toggle(owner.name);
        }
    }
}
