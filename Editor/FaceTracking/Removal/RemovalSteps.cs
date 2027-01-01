using System.Collections.Generic;
using nadena.dev.modular_avatar.core;
using UnityEngine;

namespace Inso.FaceTracking
{
    internal sealed class RemovalSteps
    {
        public readonly struct ListEntry
        {
            public readonly Component Component;
            public readonly string List;
            public readonly int Index;

            public ListEntry(Component component, string list, int index)
            {
                Component = component;
                List = list;
                Index = index;
            }
        }

        /// <summary>
        /// An old controller that is swapped for one with only the layers worth keeping.
        /// </summary>
        public sealed class Swap
        {
            public Component Component;
            public string Path;
            public Object Kept;
        }

        public sealed class OldParameter
        {
            public ModularAvatarParameters List;
            public string Name;
        }

        public readonly List<Component> Components = new();

        /// <summary>
        /// List entries to delete from a component that also holds other controllers,
        /// or menus and parameters that mods use.
        /// </summary>
        public readonly List<ListEntry> Entries = new();

        public readonly List<Swap> Swaps = new();

        /// <summary>
        /// Components whose menus and synced parameters are cut down to what is still used.
        /// </summary>
        public readonly List<Component> Trims = new();

        /// <summary>
        /// Components that also hold other animators.
        /// Their menus and synced parameters only lose what the old setup used.
        /// </summary>
        public readonly List<Component> SharedTrims = new();

        public readonly List<OldParameter> Parameters = new();

        /// <summary>Tells which menu entries and parameters are still used.</summary>
        public readonly ParameterCleanupRules Rules = new();

        /// <summary>
        /// Objects that held nothing but the old setup, so menus next to it belong to it as well.
        /// </summary>
        public readonly HashSet<GameObject> Homes = new();

        /// <summary>The same in words, for the Inspector and the report.</summary>
        public readonly List<string> Notes = new();
    }
}
