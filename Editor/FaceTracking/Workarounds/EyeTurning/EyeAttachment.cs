using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Makes eyeballs follow their bone completely. Many avatars only attach them partly,
    /// so they turn less than the bone and get squashed.
    /// </summary>
    internal static class EyeAttachment
    {
        /// <summary>Gives the avatar new meshes, so only call this on the build copy.</summary>
        public static void Attach(VRCAvatarDescriptor avatar, Transform eye)
        {
            var smallestWeight = new EyeMesh(avatar, eye).EyeballWeight;

            // Nothing follows this bone
            if (smallestWeight <= 0) return;

            foreach (var renderer in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.sharedMesh == null) continue;

                var isEyeBone = EyeMovement.FindEyeBones(renderer, eye);

                if (!isEyeBone.Contains(true)) continue;

                renderer.sharedMesh = Attach(renderer.sharedMesh, isEyeBone, smallestWeight);
            }
        }

        private static Mesh Attach(Mesh original, bool[] isEyeBone, float smallestWeight)
        {
            var oldWeights = original.GetAllBoneWeights().ToArray();
            var counts = new List<byte>();
            var weights = new List<BoneWeight1>();
            var start = 0;
            var hasEyeball = false;

            foreach (var count in original.GetBonesPerVertex().ToArray())
            {
                var point = new ArraySegment<BoneWeight1>(oldWeights, start, count);
                var isEyeball = EyeWeight(point, isEyeBone) >= smallestWeight;
                var kept = isEyeball ? Attach(point, isEyeBone) : point;

                hasEyeball |= isEyeball;
                counts.Add((byte)kept.Count);
                weights.AddRange(kept);
                start += count;
            }

            // Clothes often list all bones of the avatar without following the eyes
            if (!hasEyeball) return original;

            var mesh = Object.Instantiate(original);

            mesh.name = original.name;

            using var newCounts = new NativeArray<byte>(counts.ToArray(), Allocator.Temp);
            using var newWeights = new NativeArray<BoneWeight1>(weights.ToArray(), Allocator.Temp);

            mesh.SetBoneWeights(newCounts, newWeights);

            return mesh;
        }

        /// <summary>The bones that one point of the mesh follows from now on.</summary>
        private static IReadOnlyCollection<BoneWeight1> Attach(ArraySegment<BoneWeight1> point, bool[] isEyeBone)
        {
            var eyeWeight = EyeWeight(point, isEyeBone);

            // The weights of a point always have to add up to 1
            return point
                .Where(bone => isEyeBone[bone.boneIndex])
                .Select(bone => new BoneWeight1 { boneIndex = bone.boneIndex, weight = bone.weight / eyeWeight })
                .ToList();
        }

        private static float EyeWeight(ArraySegment<BoneWeight1> point, bool[] isEyeBone)
        {
            return point.Where(bone => isEyeBone[bone.boneIndex]).Sum(bone => bone.weight);
        }
    }
}
