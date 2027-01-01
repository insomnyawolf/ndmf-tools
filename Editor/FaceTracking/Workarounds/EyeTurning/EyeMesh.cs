using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>The parts of the avatar's meshes that follow one eye bone.</summary>
    internal sealed class EyeMesh
    {
        // Points that follow the bone less than this, compared to the strongest one,
        // are skin around the eye
        private const float EyeballShare = 0.5f;

        private const float FullShape = 100;

        private sealed class Part
        {
            public Mesh Mesh;

            /// <summary>From the points of the mesh to where they are on the avatar.</summary>
            public Matrix4x4 ToWorld;

            /// <summary>How firmly each point follows the eye bone, from 0 to 1.</summary>
            public float[] Weights;
        }

        private readonly List<Part> Parts = new();

        /// <summary>
        /// How firmly the mesh follows the bone, from 0 to 1. 0 when nothing follows it.
        /// </summary>
        public readonly float Weight;

        /// <summary>Points that follow the bone at least this much are part of the eyeball.</summary>
        public float EyeballWeight => Weight * EyeballShare;

        public EyeMesh(VRCAvatarDescriptor avatar, Transform eye)
        {
            foreach (var renderer in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.sharedMesh == null) continue;

                var isEyeBone = EyeMovement.FindEyeBones(renderer, eye);

                if (!isEyeBone.Contains(true)) continue;

                var weights = renderer.sharedMesh.boneWeights.Select(point => EyeMovement.EyeWeight(point, isEyeBone)).ToArray();

                var bone = Array.IndexOf(isEyeBone, true);

                // A mesh that was swapped can have fewer bones than its renderer
                if (bone >= renderer.sharedMesh.bindposes.Length) continue;

                var toWorld = renderer.bones[bone].localToWorldMatrix * renderer.sharedMesh.bindposes[bone];

                Parts.Add(new Part { Mesh = renderer.sharedMesh, ToWorld = toWorld, Weights = weights });
                Weight = Mathf.Max(Weight, weights.DefaultIfEmpty().Max());
            }
        }

        /// <summary>
        /// How far a blendshape moves the eyeball, compared to the size of the eyeball.
        /// </summary>
        public float Movement(string shapeName) => Parts.Select(part => Movement(part, shapeName)).DefaultIfEmpty().Max();

        /// <summary>
        /// How far the front of the eyeball is from a place behind it, in meters.
        /// Negative when the eyeball is behind that place.
        /// </summary>
        public float Depth(Vector3 place, Vector3 forward)
        {
            return Parts
                .SelectMany(part => EyeballPoints(part).Select(point => part.ToWorld.MultiplyPoint3x4(point)))
                .Select(point => Vector3.Dot(point - place, forward))
                .DefaultIfEmpty()
                .Max();
        }

        private IEnumerable<Vector3> EyeballPoints(Part part)
        {
            return part.Mesh.vertices.Where((_, point) => part.Weights[point] >= EyeballWeight);
        }

        private float Movement(Part part, string shapeName)
        {
            var shape = part.Mesh.GetBlendShapeIndex(shapeName);

            if (shape < 0 || Weight <= 0) return 0;

            var points = Enumerable.Range(0, part.Weights.Length).Where(point => part.Weights[point] >= EyeballWeight).ToList();

            if (points.Count == 0) return 0;

            var places = part.Mesh.vertices;
            var bounds = new Bounds(places[points[0]], Vector3.zero);

            foreach (var point in points)
            {
                bounds.Encapsulate(places[point]);
            }

            var size = bounds.size.magnitude;

            if (size <= 0) return 0;

            var lastFrame = part.Mesh.GetBlendShapeFrameCount(shape) - 1;
            var movements = new Vector3[places.Length];

            part.Mesh.GetBlendShapeFrameVertices(shape, lastFrame, movements, null, null);

            // The average, because a lid can have a few points in common with the eyeball
            var average = points.Average(point => movements[point].magnitude);
            var atFull = FullShape / part.Mesh.GetBlendShapeFrameWeight(shape, lastFrame);

            return average * atFull / size;
        }
    }
}
