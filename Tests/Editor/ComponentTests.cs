using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Inso.Tests
{
    public class ComponentTests
    {
        /// <summary>The namespace says in which folder and menu the rest of a tool is.</summary>
        [Test]
        public void EveryComponentIsInOurMenu()
        {
            var components = typeof(Inso.Core.InsoComponentBase).Assembly.GetTypes()
                .Where(type => type.IsSubclassOf(typeof(MonoBehaviour)) && !type.IsAbstract)
                .ToList();

            Assert.IsNotEmpty(components);

            foreach (var component in components)
            {
                var menu = component.GetCustomAttributes(typeof(AddComponentMenu), false).Cast<AddComponentMenu>().SingleOrDefault();

                Assert.IsNotNull(menu, $"{component.Name} has no menu");
                StringAssert.StartsWith("Inso Tools/", menu.componentMenu);
            }
        }
    }
}
