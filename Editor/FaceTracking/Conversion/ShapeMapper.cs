using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Finds the native mappings that replace one old animator:
    /// every tracking input is moved on its own, and the blendshapes that respond,
    /// directly or through other parameters, become mappings.
    /// </summary>
    internal sealed class ShapeMapper
    {
        // Shapes that change less than this, out of FullShape, do not move at all.
        // It only absorbs rounding errors
        private const float Still = 0.01f;

        private const float MinMultiplier = 0.01f;

        // Multipliers are rounded to two decimals
        private const float MultiplierSteps = 100;

        private const float FullShape = 100;

        private sealed class Target
        {
            public string Shape;
            public SkinnedMeshRenderer Mesh;
        }

        private readonly VRCAvatarDescriptor Avatar;
        private readonly ConversionInput Input;
        private readonly AnimatorProbe Probe;
        private readonly Dictionary<(string Key, string Shape), ShapeMapping> Mappings;
        private readonly ConversionResult Result;

        // Blendshapes that this avatar has, by the number of the output that moves them
        private readonly Dictionary<int, Target> Targets = new();
        private readonly HashSet<int> Mapped = new();

        // What the animator writes while nothing is tracked
        private readonly List<float[]> Neutral;

        /// <param name="mappings">
        /// the ones found so far, also from other animators. New ones are added to it.
        /// </param>
        public ShapeMapper(VRCAvatarDescriptor avatar, ConversionInput input, AnimatorProbe probe,
            Dictionary<(string Key, string Shape), ShapeMapping> mappings, ConversionResult result)
        {
            Avatar = avatar;
            Input = input;
            Probe = probe;
            Mappings = mappings;
            Result = result;
            Neutral = probe.Evaluate(new Dictionary<string, float>());
        }

        public void Run()
        {
            FindTargets();

            foreach (var name in Probe.UsedSources)
            {
                var source = VrcftSources.All[name];

                foreach (var direction in source.Directions)
                {
                    MapDirection(source, direction);
                }
            }

            foreach (var target in Targets)
            {
                if (!Mapped.Contains(target.Key))
                {
                    MapGatedShape(target.Key, target.Value);
                }
            }

            KeepOtherOutputs();
        }

        private void FindTargets()
        {
            var missing = new SortedSet<string>();

            for (var i = 0; i < Probe.Outputs.Count; i++)
            {
                var output = Probe.Outputs[i];

                if (!output.IsBlendshape || !Probe.Moving.Contains(i) || !Probe.IsTracked(i)) continue;

                if (Probe.Replaced.Contains(i))
                {
                    Result.KeptStill.Add(output.ShapeName);
                    continue;
                }

                var mesh = AvatarSearch.FindRenderer(Avatar, Input.PathRoot, output.Path);

                if (mesh == null || mesh.sharedMesh == null)
                {
                    missing.Add($"{output.Path} (mesh object not found)");
                    continue;
                }

                if (mesh.sharedMesh.GetBlendShapeIndex(output.ShapeName) < 0)
                {
                    missing.Add($"{output.Path}: {output.ShapeName}");
                    continue;
                }

                Targets[i] = new Target { Shape = output.ShapeName, Mesh = mesh };
            }

            if (missing.Count > 0)
            {
                Result.NotOnAvatar.Add($"\t{Input.Asset.name}\n\t\t{string.Join("\n\t\t", missing)}");
            }
        }

        private void MapDirection(TrackingSource source, SourceDirection direction)
        {
            var response = new DirectionResponse(Probe, source, direction, Neutral);
            var moving = Targets.Where(target => response.AtFull(target.Key) >= Still).ToList();

            // Shapes that share a bent input are steps of one motion,
            // so all of them follow their curve
            var areCurved = moving.Any(target => response.IsBent(target.Key));

            foreach (var target in moving)
            {
                MapShape(target.Key, target.Value, source, direction, response, areCurved);
            }
        }

        private void MapShape(int output, Target target, TrackingSource source, SourceDirection direction,
            DirectionResponse response, bool isCurved)
        {
            var keys = ShapeNames.KeysFor(direction, target.Shape).ToList();

            // Most inputs with one key equal that key, but the two steps of a long tongue do not
            var strength = direction.Keys.Length == 1 ? direction.Strength : keys[0];
            var curve = strength != keys[0] ? strength : null;
            var multiplier = ToMultiplier(response.AtFull(output));
            float? multiplierForSet = null;

            if (isCurved && keys.Count == 1)
            {
                var samples = response.Curve(output);

                // A set only stops at 100%, so it can't replace a curve with another maximum
                if (curve == null && multiplier == 1)
                {
                    multiplierForSet = CurveExpression.MultiplierForSet(samples);
                }

                curve = CurveExpression.Create(strength, samples) ?? curve;
            }

            foreach (var key in keys)
            {
                AddIfStronger(new ShapeMapping
                {
                    Key = key,
                    Shape = target.Shape,
                    Source = source.Name,
                    Multiplier = multiplier,
                    Curve = curve,
                    MultiplierForSet = multiplierForSet,
                    Note = CurveNote(curve, response.IsBent(output))
                });
            }

            UseMesh(target.Mesh);
            Mapped.Add(output);
        }

        private static string CurveNote(string curve, bool isBent)
        {
            if (curve != null) return "(follows the old curve)";

            return isBent ? "(curve is not linear)" : "";
        }

        /// <summary>
        /// Several inputs can move the same shape with the same key. The strongest one counts.
        /// </summary>
        private void AddIfStronger(ShapeMapping mapping)
        {
            var id = (mapping.Key, mapping.Shape);

            if (Mappings.TryGetValue(id, out var known) && known.Multiplier >= mapping.Multiplier) return;

            Mappings[id] = mapping;
        }

        /// <summary>Even the weakest shape stays connected instead of being rounded to 0.</summary>
        private static float ToMultiplier(float response)
        {
            var multiplier = Mathf.Min(ShapeMapping.MaxMultiplier, response / FullShape);
            var rounded = Mathf.Round(multiplier * MultiplierSteps) / MultiplierSteps;

            return Mathf.Max(MinMultiplier, rounded);
        }

        /// <summary>
        /// Maps a shape that only moves when a second input is also active,
        /// e.g. MouthClosed limited by JawOpen.
        /// </summary>
        private void MapGatedShape(int output, Target target)
        {
            var search = new GatedShapeSearch(Probe, Neutral, output, target.Shape);
            var gated = search.FindStrongest();

            // Native expressions can multiply, so check that the old animator did just that
            if (gated == null || gated.Response < Still || !search.IsProduct(gated))
            {
                KeepInAnimator(output);
                return;
            }

            var key = ShapeNames.KeysFor(gated.Direction, target.Shape).First();

            AddIfStronger(new ShapeMapping
            {
                Key = key,
                Shape = target.Shape,
                Source = gated.Source.Name,
                Multiplier = ToMultiplier(gated.Response),
                Curve = $"clamp({gated.Direction.Strength}, 0, 1) * clamp({gated.GateDirection.Strength}, 0, 1)",
                Note = $"(together with {gated.Gate.Name})"
            });

            UseMesh(target.Mesh);
        }

        /// <summary>
        /// Bones, materials and objects have no native version,
        /// also when a menu toggle has to be on first.
        /// </summary>
        private void KeepOtherOutputs()
        {
            foreach (var output in Probe.OutputSources.Keys)
            {
                var animated = Probe.Outputs[output];

                if (!Probe.IsTracked(output) || animated.IsBlendshape || animated.IsParameter) continue;

                var isOnAvatar = AvatarSearch.SearchRoots(Avatar, Input.PathRoot).Any(root => root.Find(animated.Path) != null);

                if (isOnAvatar)
                {
                    KeepInAnimator(output);
                }
            }
        }

        private void KeepInAnimator(int output)
        {
            if (!Result.Unconverted.TryGetValue(Input.Asset, out var outputs))
            {
                outputs = new HashSet<AnimatorOutput>();
                Result.Unconverted[Input.Asset] = outputs;
            }

            outputs.Add(Probe.Outputs[output]);
        }

        private void UseMesh(SkinnedMeshRenderer mesh)
        {
            if (!Result.Meshes.Contains(mesh))
            {
                Result.Meshes.Add(mesh);
            }
        }
    }
}
