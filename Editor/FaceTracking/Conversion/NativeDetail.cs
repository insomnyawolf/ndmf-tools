using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Maps keys to their own shapes where the mesh has them,
    /// and switches off what the old animator merged or faked.
    /// </summary>
    internal sealed class NativeDetail
    {
        private readonly ConversionResult Result;

        // For each mesh, its shapes by their name in a common spelling
        private readonly List<Dictionary<string, string>> ShapesByMesh;

        // Shapes that stay in the animator, e.g. behind a menu toggle.
        // They must not get a second system
        private readonly HashSet<string> AnimatedShapes;

        // Shapes that no old animator moves, because one keeps them at 0.
        // Moving them as well could double a movement
        private readonly HashSet<string> StillShapes;

        public NativeDetail(ConversionResult result)
        {
            Result = result;
            ShapesByMesh = result.Meshes.Select(mesh => ShapesOf(mesh.sharedMesh)).ToList();

            var animated = result.Unconverted.Values
                .SelectMany(outputs => outputs)
                .Where(output => output.IsBlendshape)
                .Select(output => output.ShapeName);

            AnimatedShapes = new HashSet<string>(animated);

            StillShapes = new HashSet<string>(result.KeptStill);
            StillShapes.ExceptWith(result.Mappings.Select(mapping => mapping.Shape));
        }

        private static Dictionary<string, string> ShapesOf(Mesh mesh)
        {
            var shapes = new Dictionary<string, string>();

            for (var i = 0; i < mesh.blendShapeCount; i++)
            {
                var name = mesh.GetBlendShapeName(i);
                var cleanName = ShapeNames.Clean(name);

                // A mesh can have both TongueUp and the base avatar's own tongue_up.
                // Prefer the name that is a native key
                var isBetter = shapes.TryGetValue(cleanName, out var known) && !IsNativeKey(known) && IsNativeKey(name);

                if (known == null || isBetter)
                {
                    shapes[cleanName] = name;
                }
            }

            return shapes;
        }

        private static bool IsNativeKey(string name) => Enum.IsDefined(typeof(VRCAvatarDescriptor.FaceTrackingKey), name);

        public void Apply()
        {
            ReplaceMergedShapes();
            AddExactShapes();
            AddSimilarShapes();
            ReplaceFakedShapes();

            var sorted = MappingOrder.Sort(Result.Mappings);

            Result.Mappings.Clear();
            Result.Mappings.AddRange(sorted);
        }

        /// <summary>
        /// Merged shapes whose left and right versions exist on every mesh that has the merged one.
        /// </summary>
        private void ReplaceMergedShapes()
        {
            foreach (var mapping in Result.Mappings)
            {
                var shape = ShapeNames.Clean(mapping.Shape);
                var left = shape + "left";
                var right = shape + "right";

                if (!HasNativeKey(left) || !HasNativeKey(right)) continue;

                var meshesWithShape = ShapesByMesh.Where(shapes => shapes.ContainsKey(shape)).ToList();

                if (meshesWithShape.Count == 0) continue;
                if (!meshesWithShape.All(shapes => shapes.ContainsKey(left) && shapes.ContainsKey(right))) continue;

                mapping.Replace("(uses separate left and right shapes)");
            }
        }

        private static bool HasNativeKey(string cleanName) =>
            Enum.TryParse<VRCAvatarDescriptor.FaceTrackingKey>(cleanName, ignoreCase: true, out _);

        /// <summary>Every key moves the shape with its own name.</summary>
        private void AddExactShapes()
        {
            foreach (var nativeKey in VrcftSources.NativeKeys)
            {
                var key = nativeKey.ToString();

                // Meshes can spell the same shape differently,
                // and native tracking needs the exact name
                for (var i = 0; i < ShapesByMesh.Count; i++)
                {
                    if (!ShapesByMesh[i].TryGetValue(ShapeNames.Clean(key), out var shape)) continue;
                    if (HasExactMapping(key, Result.Meshes[i].sharedMesh)) continue;

                    AddNative(key, shape, "(added for full detail)");
                }
            }
        }

        private bool HasExactMapping(string key, Mesh mesh)
        {
            return Result.Mappings.Any(mapping =>
                mapping.Key == key
                && ShapeNames.Clean(mapping.Shape) == ShapeNames.Clean(key)
                && mesh.GetBlendShapeIndex(mapping.Shape) >= 0);
        }

        /// <summary>
        /// Keys that still move nothing use merged, SRanipal, ARKit or FACS shapes,
        /// under the names VRChat's Auto-Fill knows.
        /// </summary>
        private void AddSimilarShapes()
        {
            foreach (var nativeKey in VrcftSources.NativeKeys)
            {
                var key = nativeKey.ToString();

                if (Result.Mappings.Any(mapping => mapping.IsEnabled && mapping.Key == key)) continue;

                foreach (var shapes in ShapesByMesh)
                {
                    var name = ShapeNames.OtherNames(nativeKey).FirstOrDefault(other => shapes.ContainsKey(ShapeNames.Clean(other)));

                    if (name == null) continue;

                    var shape = shapes[ShapeNames.Clean(name)];

                    if (Result.Mappings.Any(mapping => mapping.Key == key && mapping.Shape == shape)) continue;

                    AddNative(key, shape, "(added for full detail, similar shape)");
                }
            }
        }

        /// <summary>
        /// Brow, eye, nose and cheek shapes faked from another area,
        /// when their own area drives them too.
        /// </summary>
        private void ReplaceFakedShapes()
        {
            foreach (var mapping in Result.Mappings)
            {
                var area = ShapeNames.UpperFaceArea(mapping.Shape);

                if (area == null || ShapeNames.UpperFaceArea(mapping.Key) == area) continue;

                var hasRealTracking = Result.Mappings.Any(other =>
                    other.IsEnabled
                    && other.Shape == mapping.Shape
                    && ShapeNames.UpperFaceArea(other.Key) == area);

                if (hasRealTracking)
                {
                    mapping.Replace("(uses real tracking instead)");
                }
            }
        }

        private void AddNative(string key, string shape, string note)
        {
            if (AnimatedShapes.Contains(shape) || StillShapes.Contains(shape)) return;

            Result.Mappings.Add(new ShapeMapping
            {
                Key = key,
                Shape = shape,
                Source = "native",
                Multiplier = 1,
                Note = note
            });
        }
    }
}
