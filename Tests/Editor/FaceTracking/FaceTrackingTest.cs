using System.Collections.Generic;
using System.Linq;
using Inso.FaceTracking;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using static Inso.Tests.TestAnimators;

namespace Inso.Tests.FaceTracking
{
    /// <summary>An avatar with a face, and a converter that has nothing to convert yet.</summary>
    public abstract class FaceTrackingTest : AvatarTest
    {
        protected const string FacePath = "Outfit/Face";
        protected const string JawInput = "FT/v2/JawOpen";

        /// <summary>A shape that no tracking input is named after.</summary>
        protected const string OtherShape = "TongueOutStep1";

        protected GameObject Outfit { get; private set; }
        private protected FaceTrackingToVRChatNative Converter { get; private set; }

        [SetUp]
        public void CreateFace()
        {
            var shapeNames = VrcftSources.NativeKeys.Select(key => key.ToString()).Append(OtherShape);

            Outfit = AddChild("Outfit");
            AddChildWith<SkinnedMeshRenderer>("Face", Outfit).sharedMesh = TestMeshes.WithShapes(shapeNames);
            AddChild("Ear", Outfit);
            Converter = AddChildWith<FaceTrackingToVRChatNative>("Converter");
        }

        private protected ConversionResult Analyse() => FaceTrackingConversion.Analyse(Avatar, Converter);

        /// <summary>Converts only these controllers.</summary>
        private protected ConversionResult Convert(params AnimatorController[] controllers)
        {
            Converter.controllers = new List<Object>(controllers);

            return Analyse();
        }

        /// <summary>A face shape that goes from 0 to a weight with an input.</summary>
        protected static BlendTree ShapeBlend(string parameter, string shapeName, float weight = 100)
        {
            return Blend(parameter, Shape(FacePath, shapeName, 0), Shape(FacePath, shapeName, weight));
        }

        protected ModularAvatarMergeAnimator AddMergeAnimator(string name, RuntimeAnimatorController controller, GameObject pathRoot = null)
        {
            var merge = AddChildWith<ModularAvatarMergeAnimator>(name);

            merge.animator = controller;
            merge.pathMode = MergeAnimatorPathMode.Relative;

            if (pathRoot != null)
            {
                merge.relativePathRoot.Set(pathRoot);
            }

            return merge;
        }
    }
}
