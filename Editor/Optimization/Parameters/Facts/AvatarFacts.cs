using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.Optimization
{
    internal sealed class AvatarFacts
    {
        // The parameters of the list that VRChat uses for avatars without their own
        private static readonly string[] DefaultParameters = { "VRCEmote", "VRCFaceBlendH", "VRCFaceBlendV" };

        private readonly Dictionary<string, ParameterFacts> Facts = new();

        /// <param name="names">the parameters in the avatar's list.</param>
        public AvatarFacts(IEnumerable<string> names)
        {
            foreach (var name in names)
            {
                Facts[name] = new ParameterFacts();
            }
        }

        /// <summary>The parameters in the avatar's list.</summary>
        public IReadOnlyCollection<string> Names => Facts.Keys;

        public ParameterFacts this[string name] => Facts[name];

        /// <summary>
        /// Returns false for names that are not in the avatar's list, which includes empty ones.
        /// </summary>
        public bool TryGet(string name, out ParameterFacts facts)
        {
            facts = null;

            return !string.IsNullOrEmpty(name) && Facts.TryGetValue(name, out facts);
        }

        public void MarkRead(string name)
        {
            if (TryGet(name, out var facts))
            {
                facts.IsRead = true;
            }
        }

        /// <summary>For animators that do something else below 0 than at 0.</summary>
        public void MarkSignRead(string name)
        {
            if (TryGet(name, out var facts))
            {
                facts.IsSignRead = true;
            }
        }

        /// <summary>
        /// For things that name a parameter in a way this tool doesn't know:
        /// they may read it and set it.
        /// </summary>
        public void MarkMentioned(string name, string place)
        {
            if (!TryGet(name, out var facts)) return;

            facts.IsRead = true;
            facts.IsSignRead = true;
            facts.AddUnknown($"used by {place}");
        }

        /// <summary>
        /// Any text that is the name of a parameter counts,
        /// because this tool doesn't know what the script does with it.
        /// </summary>
        public void MarkAllMentioned(Object script, string place)
        {
            using var data = new SerializedObject(script);

            foreach (var text in SerializedData.Texts(data))
            {
                MarkMentioned(text, place);
            }
        }

        /// <summary>
        /// Reads everything on the avatar. Returns null when it has an animator that can't be read.
        /// </summary>
        public static AvatarFacts Collect(VRCAvatarDescriptor avatar, IEnumerable<string> names)
        {
            var facts = new AvatarFacts(names);

            if (!facts.TryCollectAnimators(avatar)) return null;

            MenuFacts.Collect(facts, avatar.expressionsMenu);
            ComponentFacts.Collect(facts, avatar);

            return facts;
        }

        private bool TryCollectAnimators(VRCAvatarDescriptor avatar)
        {
            var layers = avatar.baseAnimationLayers.Concat(avatar.specialAnimationLayers).ToList();
            var usesDefaultAnimators = !avatar.customizeAnimationLayers || layers.Any(layer => layer.isDefault);

            if (usesDefaultAnimators)
            {
                MarkDefaultParameters();
            }

            foreach (var layer in layers)
            {
                if (layer.isDefault || layer.animatorController == null) continue;

                if (!(layer.animatorController is AnimatorController controller))
                {
                    Debug.LogWarning($"{ExpressionParameterReducer.LogPrefix}The {layer.type} animator '{layer.animatorController.name}' of '{avatar.name}' "
                        + "is not a normal animator controller and can't be read, so no parameters were reduced.");
                    return false;
                }

                new AnimatorFacts(this, controller).Collect();
            }

            return true;
        }

        private void MarkDefaultParameters()
        {
            foreach (var name in DefaultParameters)
            {
                MarkMentioned(name, "VRChat's default animators");
            }
        }
    }
}
