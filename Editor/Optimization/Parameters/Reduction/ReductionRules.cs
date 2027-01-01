using UnityEngine;
using Parameter = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.Parameter;
using ValueType = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.ValueType;

namespace Inso.Optimization
{
    /// <summary>Decides how small a parameter can be. Changes nothing itself.</summary>
    internal static class ReductionRules
    {
        // Without a sign, 7 bits have steps of 1/126. With one, 8 bits have steps of 1/127
        private const int UnsignedFloatBits = 7;

        /// <param name="parameter">has to be synced.</param>
        public static Reduction Decide(Parameter parameter, ParameterFacts facts, ParameterReductionConfig settings)
        {
            if (settings.IsLosslessEnabled && !facts.IsRead) return DecideUnread(facts);
            if (settings.IsPhysBoneSyncDisabled && facts.IsSetByPhysBone) return StopSyncing("every player calculates the PhysBone");
            if (settings.IsContactSyncDisabled && facts.IsSetOnlyBySharedContacts) return StopSyncing("every player calculates the contact");

            if (parameter.valueType == ValueType.Bool) return Reduction.Keep("already 1 bit");
            if (HasOwnFormat(parameter)) return Reduction.Keep("already has its own bit width or range");

            return parameter.valueType == ValueType.Int
                ? DecideInt(parameter, facts, settings)
                : DecideFloat(parameter, facts, settings);
        }

        private static Reduction DecideUnread(ParameterFacts facts)
        {
            return facts.IsNamed
                ? StopSyncing("no animator reads it")
                : new Reduction(ReductionKind.Remove, "nothing on the avatar uses it");
        }

        private static Reduction StopSyncing(string reason) => new Reduction(ReductionKind.StopSyncing, reason);

        /// <summary>
        /// Whether someone already chose something other than the default of 8 bits.
        /// </summary>
        private static bool HasOwnFormat(Parameter parameter) =>
            parameter.flippedRepresentation || parameter.GetBitWidthByType() != Parameter.MaxBitWidth;

        private static Reduction DecideInt(Parameter parameter, ParameterFacts facts, ParameterReductionConfig settings)
        {
            if (!settings.IsLosslessEnabled) return Reduction.Keep("\"Remove wasted bits\" is off");
            if (UnknownValues(facts) is { } unknown) return Reduction.Keep(unknown);
            if (GoesBelowZero(parameter, facts)) return Reduction.Keep("goes below 0");

            var highestSet = Mathf.CeilToInt(Mathf.Max(facts.Highest, parameter.defaultValue));
            var highest = Mathf.Max(highestSet, facts.HighestCompared);

            if (highest <= 1 && IsSwitch(parameter, facts)) return new Reduction(ReductionKind.ToBool, "only 0 or 1");

            var bits = BitsFor(highest);

            if (bits >= Parameter.MaxBitWidth) return Reduction.Keep($"goes up to {highest}");

            return new Reduction(ReductionKind.FewerBits, $"goes up to {highest}", bits);
        }

        private static Reduction DecideFloat(Parameter parameter, ParameterFacts facts, ParameterReductionConfig settings)
        {
            if (!settings.IsImperceptibleEnabled) return Reduction.Keep("\"Shrink decimal values\" is off");

            var unknown = UnknownValues(facts);

            // A custom fade only works on numbers
            var canBeBool = unknown == null && IsSwitch(parameter, facts) && !parameter.useCustomLerpDuration;

            if (canBeBool) return new Reduction(ReductionKind.ToBool, "only 0 or 1");

            var goesBelowZero = GoesBelowZero(parameter, facts);

            if (unknown == null && !goesBelowZero) return Unsigned("never goes below 0");

            // Whatever sets it, the animators can't show a difference
            if (!facts.IsSignRead && parameter.defaultValue >= 0) return Unsigned("everything below 0 looks the same as 0");

            return Reduction.Keep(unknown ?? "goes below 0");
        }

        private static Reduction Unsigned(string reason) => new Reduction(ReductionKind.Unsigned, reason, UnsignedFloatBits);

        /// <summary>
        /// Why it can have values that this tool doesn't know, or null when all of them are known.
        /// </summary>
        private static string UnknownValues(ParameterFacts facts)
        {
            if (facts.UnknownReason != null) return facts.UnknownReason;

            return facts.HasKnownValues ? null : "nothing on the avatar sets it, so its values are not known";
        }

        private static bool GoesBelowZero(Parameter parameter, ParameterFacts facts) => facts.Lowest < 0 || parameter.defaultValue < 0;

        /// <summary>Whether it is only ever set to exactly 0 or 1.</summary>
        private static bool IsSwitch(Parameter parameter, ParameterFacts facts)
        {
            var isDefaultSwitch = parameter.defaultValue == 0 || parameter.defaultValue == 1;

            return isDefaultSwitch && facts.IsOnlyZeroOrOne;
        }

        private static int BitsFor(int highest)
        {
            int bits = Parameter.MinBitWidth;

            while (bits < Parameter.MaxBitWidth && highest >= 1 << bits)
            {
                bits++;
            }

            return bits;
        }
    }
}
