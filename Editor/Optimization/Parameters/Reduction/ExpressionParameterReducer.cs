using System;
using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using Parameter = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.Parameter;
using ValueType = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.ValueType;

namespace Inso.Optimization
{
    internal static class ExpressionParameterReducer
    {
        internal const string LogPrefix = "[Parameter Reducer] ";

        /// <summary>Only call this on the build copy. The original list is not changed.</summary>
        public static void Apply(VRCAvatarDescriptor avatar, ParameterReductionConfig settings)
        {
            var original = avatar.expressionParameters;

            if (original == null || original.parameters == null) return;

            var names = MenuParameters.AllOf(original);
            var facts = AvatarFacts.Collect(avatar, names);

            if (facts == null) return;

            var reduced = AssetCopy.Of(original);
            var report = new ReductionReport();

            reduced.parameters = Reduce(reduced.parameters, facts, settings, report);
            avatar.expressionParameters = reduced;

            Debug.Log(LogPrefix + report.Text(avatar.name, original.CalcTotalCost(), reduced.CalcTotalCost()));
        }

        private static bool HasName(Parameter parameter) => !string.IsNullOrEmpty(parameter?.name);

        private static Parameter[] Reduce(Parameter[] parameters, AvatarFacts facts, ParameterReductionConfig settings, ReductionReport report)
        {
            var staying = new List<Parameter>();

            foreach (var parameter in parameters)
            {
                if (!HasName(parameter) || !parameter.networkSynced)
                {
                    staying.Add(parameter);
                    continue;
                }

                var reduction = ReductionRules.Decide(parameter, facts[parameter.name], settings);

                report.Add(parameter, reduction);

                if (reduction.Kind == ReductionKind.Remove) continue;

                Change(parameter, reduction);
                staying.Add(parameter);
            }

            return staying.ToArray();
        }

        private static void Change(Parameter parameter, Reduction reduction)
        {
            switch (reduction.Kind)
            {
                case ReductionKind.None:
                    break;

                case ReductionKind.StopSyncing:
                    parameter.networkSynced = false;
                    break;

                case ReductionKind.ToBool:
                    parameter.valueType = ValueType.Bool;
                    parameter.bitWidth = 1;
                    break;

                case ReductionKind.FewerBits:
                    parameter.bitWidth = (byte)reduction.BitWidth;
                    break;

                case ReductionKind.Unsigned:
                    parameter.bitWidth = (byte)reduction.BitWidth;
                    parameter.flippedRepresentation = true;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reduction), reduction.Kind, $"Unknown reduction for parameter '{parameter.name}'");
            }
        }
    }
}
