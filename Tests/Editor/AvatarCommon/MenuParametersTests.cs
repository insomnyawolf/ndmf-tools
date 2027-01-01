using System;
using System.Collections.Generic;
using Inso.AvatarCommon;
using NUnit.Framework;
using UnityEngine;

namespace Inso.Tests.AvatarCommon
{
    public class MenuParametersTests
    {
        private static readonly HashSet<string> Needed = new() { "Hat" };

        [Test]
        public void TrimKeepsOnlyWhatIsNeeded()
        {
            var menu = TestMenus.WithToggles("Hat", "Old");
            var trimmed = MenuParameters.Trim(menu, Needed);

            Assert.AreEqual(new[] { "Hat" }, TestMenus.Names(trimmed));
            Assert.AreEqual(new[] { "Hat", "Old" }, TestMenus.Names(menu), "The original must not change");
        }

        [Test]
        public void MenuInsideItselfCanBeTrimmed()
        {
            var used = MenuParameters.Trim(TestMenus.InsideItself("Hat", "Old"), Needed);
            var unused = MenuParameters.Trim(TestMenus.InsideItself("Old"), Needed);

            Assert.AreEqual(new[] { "Hat" }, TestMenus.Names(used));
            Assert.IsEmpty(unused.controls);
        }

        [Test]
        public void MenuInsideItselfCanBeRead()
        {
            CollectionAssert.AreEquivalent(new[] { "Hat", "Old" }, MenuParameters.AllOf(TestMenus.InsideItself("Hat", "Old")));
        }
    }

    public class SerializedDataTests
    {
        [Test]
        public void MissingPropertySaysWhatAndWhere()
        {
            var owner = new GameObject("Broken");

            try
            {
                var error = Assert.Throws<InvalidOperationException>(
                    () => SerializedData.SetReference(owner.transform, "missing", null));

                StringAssert.Contains("missing", error.Message);
                StringAssert.Contains("Broken", error.Message);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }
    }
}
