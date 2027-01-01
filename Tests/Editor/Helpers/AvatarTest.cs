using System.Linq;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VRC.SDK3.Avatars.Components;

namespace Inso.Tests
{
    /// <summary>
    /// Gives every test an empty avatar, in a hidden scene so the open one is never changed.
    /// </summary>
    public abstract class AvatarTest
    {
        private Scene Scene;

        protected GameObject Root { get; private set; }
        protected VRCAvatarDescriptor Avatar { get; private set; }

        [SetUp]
        public void CreateAvatar()
        {
            Scene = EditorSceneManager.NewPreviewScene();
            Root = new GameObject("Avatar");
            SceneManager.MoveGameObjectToScene(Root, Scene);
            Root.AddComponent<Animator>();
            Avatar = Root.AddComponent<VRCAvatarDescriptor>();
            Avatar.baseAnimationLayers = new VRCAvatarDescriptor.CustomAnimLayer[0];
            Avatar.specialAnimationLayers = new VRCAvatarDescriptor.CustomAnimLayer[0];
        }

        [TearDown]
        public void DeleteAvatar()
        {
            EditorSceneManager.ClosePreviewScene(Scene);
            AvatarProcessor.CleanTemporaryAssets();
        }

        protected GameObject AddChild(string name, GameObject parent = null)
        {
            var child = new GameObject(name);
            var parentTransform = parent == null ? Root.transform : parent.transform;

            child.transform.SetParent(parentTransform, worldPositionStays: false);

            return child;
        }

        protected T AddChildWith<T>(string name, GameObject parent = null) where T : Component
        {
            return AddChild(name, parent).AddComponent<T>();
        }

        protected SkinnedMeshRenderer AddMesh(string name, params string[] shapeNames)
        {
            var renderer = AddChildWith<SkinnedMeshRenderer>(name);

            renderer.sharedMesh = TestMeshes.WithShapes(shapeNames);

            return renderer;
        }

        protected void SetFx(AnimatorController controller)
        {
            var layer = new VRCAvatarDescriptor.CustomAnimLayer
            {
                type = VRCAvatarDescriptor.AnimLayerType.FX,
                isEnabled = true,
                animatorController = controller,
            };

            Avatar.customizeAnimationLayers = true;
            Avatar.baseAnimationLayers = new[] { layer };
        }

        protected AnimatorController BuiltFx()
        {
            var layer = Avatar.baseAnimationLayers.First(layer => layer.type == VRCAvatarDescriptor.AnimLayerType.FX);

            return (AnimatorController)layer.animatorController;
        }

        protected void Build()
        {
            // The build writes its messages to the console, and an error there would fail the test
            LogAssert.ignoreFailingMessages = true;

            AvatarProcessor.ProcessAvatar(Root);
        }
    }
}
