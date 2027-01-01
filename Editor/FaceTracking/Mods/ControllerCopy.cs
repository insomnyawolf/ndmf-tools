using System.Collections.Generic;
using Inso.AvatarCommon;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Copies a controller with its states and transitions.
    /// Clips, blend trees and behaviours are shared with the original.
    /// Needed because the conversion runs before Modular Avatar copies the controllers,
    /// so these are still the original files.
    /// </summary>
    internal sealed class ControllerCopy
    {
        private readonly Dictionary<Object, Object> Copies = new();
        private readonly HashSet<Object> Made = new();

        // Copies that can still point to parts of the original
        private readonly Queue<Object> Open = new();

        private ControllerCopy() { }

        public static AnimatorController Create(AnimatorController source)
        {
            var copier = new ControllerCopy();
            var result = (AnimatorController)copier.CopyOf(source);

            while (copier.Open.Count > 0)
            {
                copier.RedirectReferences(copier.Open.Dequeue());
            }

            return result;
        }

        private Object CopyOf(Object original)
        {
            if (Copies.TryGetValue(original, out var known)) return known;

            var copy = AssetCopy.Of(original);

            copy.hideFlags = HideFlags.None;

            Copies[original] = copy;
            Made.Add(copy);
            Open.Enqueue(copy);

            return copy;
        }

        /// <summary>
        /// Makes a copy point to other copies instead of to the original's parts.
        /// </summary>
        private void RedirectReferences(Object copy)
        {
            using var data = new SerializedObject(copy);

            foreach (var property in SerializedData.ObjectProperties(data))
            {
                var part = property.objectReferenceValue;

                if (part == null || !IsPart(part) || Made.Contains(part)) continue;

                property.objectReferenceValue = CopyOf(part);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool IsPart(Object asset)
        {
            return asset is AnimatorController
                || asset is AnimatorStateMachine
                || asset is AnimatorState
                || asset is AnimatorTransitionBase;
        }
    }
}
