using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    internal static class NativeFaceTracking
    {
        /// <summary>Only call this on the build copy.</summary>
        public static void Create(VRCAvatarDescriptor avatar, ConversionResult result, FaceTrackingToVRChatNative settings)
        {
            var mappings = result.Mappings.Where(mapping => mapping.IsEnabled).ToList();
            var nativeTracking = AddComponent(avatar);

            PreferSets(mappings);
            ApplyEyeLookStrength(mappings, settings.eyeLookStrength);
            SetUpEyelids(avatar, mappings);
            SetUpEyeGaze(avatar, nativeTracking, mappings, result, settings);

            foreach (var mesh in result.Meshes.Take(ConversionWarnings.MaxMeshes))
            {
                nativeTracking.FaceTrackingMeshes.Add(new AvatarObjectReference(mesh.gameObject));
            }

            AddCurves(nativeTracking, mappings.Where(mapping => mapping.Curve != null));
            VrcftModSupport.Apply(result.Mods, avatar, nativeTracking, settings.modSensitivity);
            AddPlainMappings(nativeTracking, mappings.Where(mapping => mapping.Curve == null));
        }

        private static ModularAvatarNativeFT AddComponent(VRCAvatarDescriptor avatar)
        {
            var holder = new GameObject("Native Face Tracking (converted)");

            holder.transform.SetParent(avatar.transform, worldPositionStays: false);

            var nativeTracking = holder.AddComponent<ModularAvatarNativeFT>();

            nativeTracking.UseAllTrackingKeys = true;

            // Mixing in the descriptor's own face tracking could move shapes twice
            nativeTracking.ClearBaseConfiguration = true;

            return nativeTracking;
        }

        /// <summary>
        /// Every expression counts towards the limits of VRChat,
        /// while a set has room for a shape on every key.
        /// </summary>
        private static void PreferSets(List<ShapeMapping> mappings)
        {
            foreach (var mapping in mappings)
            {
                if (mapping.MultiplierForSet == null) continue;

                mapping.Multiplier = mapping.MultiplierForSet.Value;
                mapping.Curve = null;
            }
        }

        /// <summary>
        /// Scales the input, not the result, so the shapes react sooner but never go past
        /// their old maximum.
        /// </summary>
        private static void ApplyEyeLookStrength(List<ShapeMapping> mappings, float strength)
        {
            foreach (var mapping in mappings)
            {
                if (!ScalesEyeLook(mapping, strength)) continue;

                if (CanScaleInSet(mapping, strength))
                {
                    mapping.Multiplier *= strength;
                    continue;
                }

                var curve = mapping.Curve ?? $"clamp({mapping.Key}, 0, 1)";

                mapping.Curve = curve.Replace(mapping.Key, $"{mapping.Key} * {VrcftSources.Number(strength)}");
            }
        }

        /// <summary>
        /// Whether the build has to write an expression for this mapping instead of using
        /// a blendshape set.
        /// </summary>
        public static bool NeedsExpression(ShapeMapping mapping, float strength)
        {
            if (mapping.Curve != null) return mapping.MultiplierForSet == null;

            return ScalesEyeLook(mapping, strength) && !CanScaleInSet(mapping, strength);
        }

        /// <summary>
        /// A set only stops at 100%, so a shape with a lower maximum would go past it when the
        /// strength is raised.
        /// </summary>
        private static bool CanScaleInSet(ShapeMapping mapping, float strength)
        {
            if (mapping.Curve != null) return false;

            var keepsMaximum = strength <= 1 || mapping.Multiplier >= 1;

            return keepsMaximum && mapping.Multiplier * strength <= ShapeMapping.MaxMultiplier;
        }

        private static bool ScalesEyeLook(ShapeMapping mapping, float strength)
        {
            return !Mathf.Approximately(strength, 1) && mapping.Key.StartsWith(VrcftSources.EyeLookKeys, StringComparison.Ordinal);
        }

        private static void SetUpEyelids(VRCAvatarDescriptor avatar, List<ShapeMapping> mappings)
        {
            // With bone or blendshape eyelids VRChat ignores the native eye closed keys and blinks
            // both eyes together
            if (UsesKeys(mappings, VrcftSources.EyeClosedKeys))
            {
                avatar.customEyeLookSettings.eyelidType = VRCAvatarDescriptor.EyelidType.FaceTracking;
            }
        }

        private static void SetUpEyeGaze(VRCAvatarDescriptor avatar, ModularAvatarNativeFT nativeTracking, List<ShapeMapping> mappings,
            ConversionResult result, FaceTrackingToVRChatNative settings)
        {
            if (EyeTurning.IsNeeded(avatar, settings, result))
            {
                EyeTurning.Add(avatar, nativeTracking, settings.eyeTurnRange);
                return;
            }

            // Mods can follow the eyes even when no shape does
            var isLookUsedByMods = result.Mods.Forwards.Values.Any(expression => expression.Contains(VrcftSources.EyeLookKeys));
            var isLookUsed = isLookUsedByMods || UsesKeys(mappings, VrcftSources.EyeLookKeys);

            if (!isLookUsed && !result.HasEyeRotation) return;

            var shouldTurn = settings.eyeTurnRange > 0;

            if (shouldTurn && EyeMovement.CanTurn(avatar))
            {
                // Without Both the eye bones stay still, and look shapes often only move the lids
                nativeTracking.EyeGaze = ModularAvatarNativeFT.EyeGazeOverride.Both;
                EyeMovement.Widen(avatar, settings.eyeTurnRange);
                return;
            }

            if (isLookUsed)
            {
                nativeTracking.EyeGaze = ModularAvatarNativeFT.EyeGazeOverride.FaceTracking;
            }

            if (shouldTurn)
            {
                Debug.LogWarning($"{FaceTrackingConversion.LogPrefix}The eye bones of '{avatar.name}' will not turn. "
                    + "Enable Eye Look on its Avatar Descriptor and set both eye bones.");
            }
        }

        /// <summary>Whether any mapping uses keys that start with this name.</summary>
        private static bool UsesKeys(List<ShapeMapping> mappings, string name)
        {
            return mappings.Any(mapping => mapping.Key.StartsWith(name, StringComparison.Ordinal) || (mapping.Curve != null && mapping.Curve.Contains(name)));
        }

        private static void AddCurves(ModularAvatarNativeFT nativeTracking, IEnumerable<ShapeMapping> mappings)
        {
            foreach (var mapping in mappings)
            {
                nativeTracking.ParameterBehaviors.Add(new ModularAvatarNativeFT.ParameterBehavior
                {
                    Target = ModularAvatarNativeFT.BehaviorTarget.ApplyToBlendshape,
                    TargetBlendshape = mapping.Shape,
                    Combine = ModularAvatarNativeFT.BehaviorCombine.Custom,
                    Expression = CreateExpression(mapping)
                });
            }
        }

        private static string CreateExpression(ShapeMapping mapping)
        {
            if (Mathf.Approximately(mapping.Multiplier, 1)) return mapping.Curve;

            return $"({mapping.Curve}) * {VrcftSources.Number(mapping.Multiplier)}";
        }

        /// <summary>
        /// A set holds one shape per key, so extra shapes on the same key go to further sets.
        /// </summary>
        private static void AddPlainMappings(ModularAvatarNativeFT nativeTracking, IEnumerable<ShapeMapping> mappings)
        {
            var sets = nativeTracking.BlendshapeSets;

            foreach (var sameKey in mappings.GroupBy(mapping => mapping.Key))
            {
                var index = 0;

                foreach (var mapping in sameKey)
                {
                    if (index == sets.Count)
                    {
                        sets.Add(CreateSet(index));
                    }

                    sets[index].Mappings.Add(new ModularAvatarNativeFT.BlendshapeMapping
                    {
                        InputName = mapping.Key,
                        BlendshapeName = mapping.Shape,
                        Multiplier = mapping.Multiplier
                    });

                    index++;
                }
            }
        }

        private static ModularAvatarNativeFT.BlendshapeSet CreateSet(int index)
        {
            return new ModularAvatarNativeFT.BlendshapeSet
            {
                Name = index == 0 ? "VRCFT" : $"VRCFT extra {index}"
            };
        }
    }
}
