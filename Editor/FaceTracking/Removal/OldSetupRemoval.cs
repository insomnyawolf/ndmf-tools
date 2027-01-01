using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Leaves the converted VRCFT setup out of the build, one component at a time,
    /// so mods on the same objects stay.
    /// </summary>
    internal static class OldSetupRemoval
    {
        /// <summary>Fills in result.Removal without changing the avatar.</summary>
        /// <param name="converted">the animators that native tracking replaces.</param>
        /// <param name="kept">for some of them, the layers that stay.</param>
        public static void Plan(VRCAvatarDescriptor avatar, AnimatorScan scan, ICollection<Object> converted,
            ConversionResult result, IReadOnlyDictionary<Object, AnimatorController> kept)
        {
            new RemovalPlanner(avatar, scan, converted, result, kept).Run();
        }

        /// <summary>Only call this on the build copy.</summary>
        public static void Apply(RemovalSteps steps, VRCAvatarDescriptor avatar)
        {
            RemoveParameters(steps);

            // Swaps go first, because deleting entries moves the ones after them
            foreach (var swap in steps.Swaps)
            {
                SerializedData.SetReference(swap.Component, swap.Path, swap.Kept);
            }

            foreach (var component in steps.Trims)
            {
                ComponentTrimming.Trim(component, steps.Rules.Needed);
            }

            foreach (var component in steps.SharedTrims)
            {
                ComponentTrimming.TrimOld(component, steps.Rules);
            }

            RemoveEntries(steps);
            RemoveComponents(steps, avatar);

            new MenuCleanup(avatar, steps).Run();
        }

        private static void RemoveParameters(RemovalSteps steps)
        {
            foreach (var group in steps.Parameters.GroupBy(parameter => parameter.List, parameter => parameter.Name))
            {
                var names = new HashSet<string>(group);

                group.Key.parameters.RemoveAll(parameter => !parameter.isPrefix && names.Contains(parameter.nameOrPrefix));
            }
        }

        private static void RemoveEntries(RemovalSteps steps)
        {
            foreach (var group in steps.Entries.Distinct().GroupBy(entry => entry.Component))
            {
                using var data = new SerializedObject(group.Key);

                // The last one goes first, because deleting moves the ones after it
                foreach (var entry in group.OrderByDescending(entry => entry.Index))
                {
                    SerializedData.Find(data, entry.List).DeleteArrayElementAtIndex(entry.Index);
                }

                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void RemoveComponents(RemovalSteps steps, VRCAvatarDescriptor avatar)
        {
            foreach (var component in steps.Components)
            {
                if (component == null) continue;

                var animator = AttachedAnimator(component, avatar);

                Object.DestroyImmediate(component);

                if (animator != null)
                {
                    Object.DestroyImmediate(animator);
                }
            }
        }

        /// <summary>
        /// The animator that Modular Avatar would have deleted together with the
        /// component, or null.
        /// </summary>
        private static Animator AttachedAnimator(Component component, VRCAvatarDescriptor avatar)
        {
            if (component.gameObject == avatar.gameObject) return null;

            return component is ModularAvatarMergeAnimator { deleteAttachedAnimator: true } ? component.GetComponent<Animator>() : null;
        }
    }
}
