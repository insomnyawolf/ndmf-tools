using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Decides which menu entries and parameters are left over from the old setup.
    /// Changes nothing itself.
    /// </summary>
    internal sealed class ParameterCleanupRules
    {
        /// <summary>Parameters that the old setup used.</summary>
        public readonly HashSet<string> Old = new();

        /// <summary>Parameters that animators which stay in the build use.</summary>
        public readonly HashSet<string> Needed = new();

        // Parameters that other components name, such as a contact
        private readonly HashSet<string> Mentioned = new();

        /// <param name="isHome">whether the menu or parameter sits next to the old setup.</param>
        public bool IsUnused(string parameter, bool isHome)
        {
            if (Needed.Contains(parameter) || Mentioned.Contains(parameter)) return false;
            if (isHome || Old.Contains(parameter)) return true;

            return VrcftSources.IsTemplateTracking(parameter);
        }

        /// <summary>
        /// Whether everything that a menu entry sets is unused.
        /// Labels set nothing, so they are not.
        /// </summary>
        public bool IsUnused(VRCExpressionsMenu.Control control, bool isHome)
        {
            var names = MenuParameters.Of(control);

            return names.Count > 0 && names.All(name => IsUnused(name, isHome));
        }

        /// <summary>
        /// Whether an entry only declares a parameter, so it can be removed on its own.
        /// </summary>
        internal static bool IsPlain(ParameterConfig parameter)
        {
            return !parameter.isPrefix
                && !parameter.internalParameter
                && string.IsNullOrEmpty(parameter.remapTo)
                && !string.IsNullOrEmpty(parameter.nameOrPrefix);
        }

        /// <summary>
        /// Anything that names a parameter, such as a contact or a VRCFury toggle, keeps it alive.
        /// </summary>
        public void AddMentions(MonoBehaviour component)
        {
            if (IsCleaned(component)) return;

            using var data = new SerializedObject(component);

            Mentioned.UnionWith(SerializedData.Texts(data));
        }

        /// <summary>
        /// The cleanup goes through these itself, so a name in them does not count as used.
        /// </summary>
        private static bool IsCleaned(MonoBehaviour component)
        {
            return component is ModularAvatarParameters
                || component is ModularAvatarMenuItem
                || component is ModularAvatarMenuInstaller
                || component is ModularAvatarNativeFT
                || component is FaceTrackingToVRChatNative;
        }
    }
}
