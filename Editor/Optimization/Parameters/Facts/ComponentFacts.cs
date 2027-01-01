using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;

namespace Inso.Optimization
{
    internal static class ComponentFacts
    {
        // VRChat adds these to the name on a PhysBone
        private static readonly string[] PhysBoneSuffixes =
        {
            VRCPhysBoneBase.PARAM_ISGRABBED,
            VRCPhysBoneBase.PARAM_ISPOSED,
            VRCPhysBoneBase.PARAM_ANGLE,
            VRCPhysBoneBase.PARAM_STRETCH,
            VRCPhysBoneBase.PARAM_SQUISH
        };

        // VRChat adds these to the name on a contact receiver, for its advanced parameters
        private static readonly string[] ContactDetailSuffixes =
        {
            ContactReceiver.PARAM_SENDER_TYPE,
            ContactReceiver.PARAM_SENDER_LOCAL_POSITION_X,
            ContactReceiver.PARAM_SENDER_LOCAL_POSITION_Y,
            ContactReceiver.PARAM_SENDER_LOCAL_POSITION_Z,
            ContactReceiver.PARAM_SENDER_LOSSY_SCALE_X,
            ContactReceiver.PARAM_SENDER_LOSSY_SCALE_Y,
            ContactReceiver.PARAM_SENDER_LOSSY_SCALE_Z,
            ContactReceiver.PARAM_SENDER_VELOCITY_X,
            ContactReceiver.PARAM_SENDER_VELOCITY_Y,
            ContactReceiver.PARAM_SENDER_VELOCITY_Z,
            ContactReceiver.PARAM_SENDER_VELOCITY_MAGNITUDE,
            ContactReceiver.PARAM_POINT_SEPARATION,
            ContactReceiver.PARAM_PROXIMITY_SPEED,
        };

        public static void Collect(AvatarFacts facts, VRCAvatarDescriptor avatar)
        {
            var localSenders = avatar.GetComponentsInChildren<ContactSender>(true).Where(sender => sender.localOnly).ToList();

            foreach (var component in avatar.GetComponentsInChildren<MonoBehaviour>(true))
            {
                // Components of a script that is not installed
                if (component == null) continue;

                switch (component)
                {
                    case ContactReceiver receiver:
                        CollectReceiver(facts, receiver, localSenders);
                        break;

                    case VRCPhysBoneBase bone:
                        CollectPhysBone(facts, bone);
                        break;

                    default:
                        facts.MarkAllMentioned(component, $"{component.GetType().Name} on '{component.name}'");
                        break;
                }
            }
        }

        private static void CollectReceiver(AvatarFacts facts, ContactReceiver receiver, IReadOnlyCollection<ContactSender> localSenders)
        {
            if (string.IsNullOrEmpty(receiver.parameter)) return;

            var isLocal = receiver.localOnly || localSenders.Any(sender => CanTouch(sender, receiver));

            if (facts.TryGet(receiver.parameter, out var main))
            {
                main.AddContact(isLocal);
            }

            // Receivers can also give details, such as a position or speed,
            // under names that start with the same text
            var detailPrefix = receiver.parameter + "_";

            foreach (var name in facts.Names)
            {
                if (!name.StartsWith(detailPrefix, StringComparison.Ordinal)) continue;

                var reason = $"may be a detail of the contact on '{receiver.name}'";

                if (IsDetail(receiver, name))
                {
                    facts[name].AddContactDetail(isLocal, reason);
                }
                else
                {
                    facts[name].AddUnknown(reason);
                }
            }
        }

        /// <summary>
        /// Other players don't have the senders that are local,
        /// so their receivers miss those touches.
        /// </summary>
        private static bool CanTouch(ContactSender sender, ContactReceiver receiver)
        {
            return receiver.allowSelf && sender.collisionTags.Intersect(receiver.collisionTags).Any();
        }

        /// <summary>
        /// Whether the receiver itself sets this parameter,
        /// instead of one that only has a similar name.
        /// </summary>
        private static bool IsDetail(ContactReceiver receiver, string name)
        {
            if (!receiver.HasAnyAdvancedParameters) return false;

            var suffix = name.Substring(receiver.parameter.Length);

            return ContactDetailSuffixes.Contains(suffix)
                || suffix.StartsWith(ContactReceiver.PARAM_COLLISION_TAG_PREFIX, StringComparison.Ordinal);
        }

        private static void CollectPhysBone(AvatarFacts facts, VRCPhysBoneBase bone)
        {
            if (string.IsNullOrEmpty(bone.parameter)) return;

            foreach (var suffix in PhysBoneSuffixes)
            {
                if (facts.TryGet(bone.parameter + suffix, out var value))
                {
                    value.AddPhysBone();
                }
            }
        }
    }
}
