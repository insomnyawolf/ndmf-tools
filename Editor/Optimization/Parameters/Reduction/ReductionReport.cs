using System;
using System.Collections.Generic;
using System.Text;
using VRC.SDK3.Avatars.ScriptableObjects;
using Parameter = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.Parameter;
using ValueType = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.ValueType;

namespace Inso.Optimization
{
    internal sealed class ReductionReport
    {
        private readonly List<string> Reduced = new();
        private readonly List<string> Kept = new();

        /// <summary>Call this before the parameter is changed.</summary>
        public void Add(Parameter parameter, Reduction reduction)
        {
            var oldFormat = $"{parameter.name}: {parameter.valueType} {parameter.GetBitWidthByType()} bit";

            if (reduction.Kind != ReductionKind.None)
            {
                Reduced.Add($"{oldFormat} > {NewFormat(reduction)}, {reduction.Reason}");
                return;
            }

            // Bools can't get smaller, so listing them would only hide the interesting ones
            if (parameter.valueType != ValueType.Bool)
            {
                Kept.Add($"{oldFormat}, {reduction.Reason}");
            }
        }

        private static string NewFormat(Reduction reduction)
        {
            return reduction.Kind switch
            {
                ReductionKind.Remove => "removed",
                ReductionKind.StopSyncing => "not synced",
                ReductionKind.ToBool => "Bool 1 bit",
                ReductionKind.FewerBits => $"{reduction.BitWidth} bit",
                ReductionKind.Unsigned => $"{reduction.BitWidth} bit unsigned",
                _ => throw new ArgumentOutOfRangeException(nameof(reduction), reduction.Kind, "Unknown reduction"),
            };
        }

        public string Text(string avatarName, int oldCost, int newCost)
        {
            var text = new StringBuilder();

            text.AppendLine($"'{avatarName}' syncs {newCost} bits instead of {oldCost}, out of {VRCExpressionParameters.MAX_PARAMETER_COST}.");
            AddList(text, "Reduced", Reduced);
            AddList(text, "Not reduced", Kept);

            return text.ToString();
        }

        private static void AddList(StringBuilder text, string title, List<string> lines)
        {
            if (lines.Count == 0) return;

            text.AppendLine($"\n{title}:");

            foreach (var line in lines)
            {
                text.AppendLine("\t" + line);
            }
        }
    }
}
