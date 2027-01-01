using System;
using System.Collections.Generic;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Lists every tracking input and the native keys it is made of.
    /// The formulas follow VRCFT's own definitions
    /// (UnifiedExpressionsParameters, EyeTrackingParams, LipShapeMerger).
    /// </summary>
    internal sealed class VrcftSourceTable
    {
        // Combined inputs that are the average of a left and a right key of the same name
        private static readonly string[] AveragedPairs =
        {
            "BrowInnerUp", "BrowOuterUp", "BrowPinch", "BrowLowerer",
            "NoseSneer", "NasalDilation", "NasalConstrict",
            "CheekSquint", "CheekPuff", "CheekSuck",
            "MouthUpperUp", "MouthUpperDeepen", "MouthLowerDown", "MouthStretch", "MouthDimple", "MouthPress", "MouthTightener", "MouthFrown",
            "LipSuckUpper", "LipSuckLower", "LipSuckCorner",
            "LipFunnelUpper", "LipFunnelLower", "LipPuckerUpper", "LipPuckerLower",
            "EyeClosed", "EyeDilation", "EyeConstrict"
        };

        // At rest the lids are not fully open in these inputs,
        // because the rest of the range is for opening them wide
        private const float LidAtRest = 0.75f;
        private const float ExpandedLidAtRest = 0.8f;

        private const float PupilAtRest = 0.5f;

        // A range this close to 1 needs no multiplication
        private const float RangeTolerance = 1e-4f;

        private readonly Dictionary<string, TrackingSource> Sources = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, TrackingSource> Build()
        {
            AddNativeKeys();
            AddAverages();

            foreach (var side in new[] { "Left", "Right" })
            {
                AddEye(side);
                AddBrowAndCheek(side);
                AddMouth(side);
            }

            AddBothEyes();
            AddBothBrowsAndCheeks();
            AddJawAndTongue();
            AddWholeMouth();
            AddLegacyLipShapes();

            return Sources;
        }

        /// <summary>Every native key is also a parameter of the same name.</summary>
        private void AddNativeKeys()
        {
            foreach (var key in VrcftSources.NativeKeys)
            {
                var name = key.ToString();

                Add(name, KeyMix.Average(name));
            }
        }

        private void AddAverages()
        {
            foreach (var pair in AveragedPairs)
            {
                Add(pair, KeyMix.BothSides(pair));
            }

            Add("EyeWiden", KeyMix.BothSides("EyeWide"));
            Add("EyesWidenToggle", KeyMix.BothSides("EyeWide"));
            Add("EyesSqueeze", KeyMix.BothSides("EyeSquint"));
            Add("EyesSqueezeToggle", KeyMix.BothSides("EyeSquint"));
            Add("CheeksSquint", KeyMix.BothSides("CheekSquint"));

            // For these, VRCFT sends the stronger side
            Add("EyeWide", KeyMix.StrongestSide("EyeWide"));
            Add("EyeSquint", KeyMix.StrongestSide("EyeSquint"));
            Add("EyesSquint", KeyMix.StrongestSide("EyeSquint"));
            Add("BrowsInnerUp", KeyMix.StrongestSide("BrowInnerUp"));
            Add("BrowsOuterUp", KeyMix.StrongestSide("BrowOuterUp"));
        }

        private void AddEye(string side)
        {
            AddLook(side);
            AddLids(side);

            AddDirections("PupilDiameter" + side, PupilAtRest,
                (1, KeyMix.Average("EyeDilation" + side)),
                (0, KeyMix.Average("EyeConstrict" + side)));
        }

        private void AddLook(string side)
        {
            // Positive X is to the right, so that is outward for the right eye only
            var outward = side == "Left" ? -1f : 1f;

            foreach (var eye in new[] { "Eye" + side, side + "Eye" })
            {
                AddDirections(eye + "X", 0,
                    (outward, KeyMix.Average("EyeLookOut" + side)),
                    (-outward, KeyMix.Average("EyeLookIn" + side)));

                AddTwoWay(eye + "Y", KeyMix.Average("EyeLookUp" + side), KeyMix.Average("EyeLookDown" + side));
            }
        }

        private void AddLids(string side)
        {
            var closed = KeyMix.Average("EyeClosed" + side);
            var wide = KeyMix.Average("EyeWide" + side);
            var squint = KeyMix.Average("EyeSquint" + side);

            AddDirections("EyeOpen" + side, 1, (0, closed));
            AddDirections(side + "EyeLid", 1, (0, closed));
            AddDirections("EyeLid" + side, LidAtRest, (0, closed), (1, wide));
            AddDirections(side + "EyeLidExpanded", ExpandedLidAtRest, (0, closed), (1, wide));

            var squeeze = AddDirections(side + "EyeLidExpandedSqueeze", ExpandedLidAtRest, (0, closed), (1, wide), (-1, squint));

            // VRCFT uses a power here, which native expressions don't have. This is close
            squeeze.Expression = $"0.8 - EyeClosed{side} * 0.8 + EyeWide{side} * 0.2 - EyeSquint{side} * EyeClosed{side}";

            Add(side + "EyeWiden", wide);
            Add(side + "EyeWidenToggle", wide);
            Add(side + "EyeSqueeze", squint);
            Add(side + "EyeSqueezeToggle", squint);
        }

        private void AddBrowAndCheek(string side)
        {
            Add("BrowUp" + side, KeyMix.BrowUp(side));
            Add("BrowDown" + side, KeyMix.BrowDown(side));

            AddTwoWay("BrowExpression" + side,
                KeyMix.Average("BrowInnerUp" + side, "BrowOuterUp" + side),
                KeyMix.BrowDown(side));

            AddTwoWay("CheekPuffSuck" + side, KeyMix.Average("CheekPuff" + side), KeyMix.Average("CheekSuck" + side));
        }

        private void AddMouth(string side)
        {
            Add("LipPucker" + side, KeyMix.Average("LipPuckerUpper" + side, "LipPuckerLower" + side));

            AddTwoWay("LipSuckFunnelUpper" + side, KeyMix.Average("LipSuckUpper" + side), KeyMix.Average("LipFunnelUpper" + side));
            AddTwoWay("LipSuckFunnelLower" + side, KeyMix.Average("LipSuckLower" + side), KeyMix.Average("LipFunnelLower" + side));
            AddTwoWay("MouthTightenerStretch" + side, KeyMix.Average("MouthTightener" + side), KeyMix.Average("MouthStretch" + side));
            AddTwoWay("MouthCornerY" + side, KeyMix.Average("MouthCornerSlant" + side), KeyMix.Average("MouthFrown" + side));

            Add("MouthSmile" + side, KeyMix.Smile(side));
            Add("MouthSad" + side, KeyMix.Sad(side));

            AddTwoWay("SmileFrown" + side, KeyMix.Smile(side), KeyMix.Average("MouthFrown" + side));
            AddTwoWay("SmileSad" + side, KeyMix.Smile(side), KeyMix.Sad(side));
        }

        private void AddBothEyes()
        {
            foreach (var eyes in new[] { "Eye", "Eyes" })
            {
                AddTwoWay(eyes + "X",
                    KeyMix.Average("EyeLookOutRight", "EyeLookInLeft"),
                    KeyMix.Average("EyeLookInRight", "EyeLookOutLeft"));

                AddTwoWay(eyes + "Y", KeyMix.BothSides("EyeLookUp"), KeyMix.BothSides("EyeLookDown"));
            }

            AddBothLids();

            foreach (var name in new[] { "PupilDilation", "PupilDiameter", "EyesDilation", "EyesPupilDiameter" })
            {
                AddDirections(name, PupilAtRest,
                    (1, KeyMix.BothSides("EyeDilation")),
                    (0, KeyMix.BothSides("EyeConstrict")));
            }
        }

        private void AddBothLids()
        {
            var closed = KeyMix.BothSides("EyeClosed");
            var wide = KeyMix.BothSides("EyeWide");
            var squint = KeyMix.BothSides("EyeSquint");

            AddDirections("EyeOpen", 1, (0, closed));
            AddDirections("CombinedEyeLid", 1, (0, closed));
            AddDirections("EyeLid", LidAtRest, (0, closed), (1, wide));

            foreach (var name in new[] { "EyeLidExpanded", "CombinedEyeLidExpanded" })
            {
                AddDirections(name, ExpandedLidAtRest, (0, closed), (1, wide));
            }

            foreach (var name in new[] { "EyeLidExpandedSqueeze", "CombinedEyeLidExpandedSqueeze" })
            {
                var squeeze = AddDirections(name, ExpandedLidAtRest, (0, closed), (1, wide), (-1, squint));

                squeeze.Expression =
                    "0.8 - (EyeClosedRight + EyeClosedLeft) * 0.4 + (EyeWideRight + EyeWideLeft) * 0.1"
                    + " - (EyeSquintRight * EyeClosedRight + EyeSquintLeft * EyeClosedLeft) * 0.5";
            }
        }

        private void AddBothBrowsAndCheeks()
        {
            var browDown = KeyMix.AverageOf(KeyMix.BrowDown("Right"), KeyMix.BrowDown("Left"));

            Add("BrowUp", KeyMix.AverageOf(KeyMix.BrowUp("Right"), KeyMix.BrowUp("Left")));
            Add("BrowDown", browDown);
            Add("BrowsDown", browDown);
            AddTwoWay("BrowExpression", KeyMix.BothSides("BrowInnerUp", "BrowOuterUp"), browDown);
            AddTwoWay("CheekPuffSuck", KeyMix.BothSides("CheekPuff"), KeyMix.BothSides("CheekSuck"));
        }

        private void AddJawAndTongue()
        {
            AddTwoWay("JawX", KeyMix.Average("JawRight"), KeyMix.Average("JawLeft"));
            AddTwoWay("JawZ", KeyMix.Average("JawForward"), KeyMix.Average("JawBackward"));

            AddTwoWay("TongueX", KeyMix.Average("TongueRight"), KeyMix.Average("TongueLeft"));
            AddTwoWay("TongueY", KeyMix.Average("TongueUp"), KeyMix.Average("TongueDown"));
            AddTwoWay("TongueArchY", KeyMix.Average("TongueCurlUp"), KeyMix.Average("TongueBendDown"));
            AddTwoWay("TongueShape", KeyMix.Average("TongueFlat"), KeyMix.Average("TongueSquish"));
        }

        private void AddWholeMouth()
        {
            var smile = KeyMix.AverageOf(KeyMix.Smile("Right"), KeyMix.Smile("Left"));
            var sad = KeyMix.AverageOf(KeyMix.Sad("Right"), KeyMix.Sad("Left"));
            var frown = KeyMix.BothSides("MouthFrown");

            AddTwoWay("MouthX",
                KeyMix.Average("MouthUpperRight", "MouthLowerRight"),
                KeyMix.Average("MouthUpperLeft", "MouthLowerLeft"));

            AddTwoWay("MouthUpperX", KeyMix.Average("MouthUpperRight"), KeyMix.Average("MouthUpperLeft"));
            AddTwoWay("MouthLowerX", KeyMix.Average("MouthLowerRight"), KeyMix.Average("MouthLowerLeft"));

            Add("MouthOpen", KeyMix.BothSides("MouthUpperUp", "MouthLowerDown"));
            Add("MouthSmile", smile);
            Add("MouthSad", frown);
            AddTwoWay("SmileFrown", smile, frown);
            AddTwoWay("SmileSad", smile, sad);
            AddTwoWay("MouthCornerY", KeyMix.BothSides("MouthCornerSlant"), frown);
            AddTwoWay("MouthTightenerStretch", KeyMix.BothSides("MouthTightener"), KeyMix.BothSides("MouthStretch"));

            Add("LipSuck", KeyMix.BothSides("LipSuckUpper", "LipSuckLower"));
            Add("LipFunnel", KeyMix.BothSides("LipFunnelUpper", "LipFunnelLower"));
            Add("LipPucker", KeyMix.BothSides("LipPuckerUpper", "LipPuckerLower"));
            AddTwoWay("LipSuckFunnelUpper", KeyMix.BothSides("LipSuckUpper"), KeyMix.BothSides("LipFunnelUpper"));
            AddTwoWay("LipSuckFunnelLower", KeyMix.BothSides("LipSuckLower"), KeyMix.BothSides("LipFunnelLower"));
        }

        private void AddLegacyLipShapes()
        {
            LegacyLipShapes.AddTo(this);

            // The first step moves during the first half of the tongue's way,
            // the second step during the rest
            AddTongueStep("TongueLongStep1", "min(1, TongueOut * 2)");
            AddTongueStep("TongueLongStep2", "max(0, TongueOut * 2 - 1)");
            AddDirections("TongueSteps", -1, (1, KeyMix.Average("TongueOut")));
        }

        private void AddTongueStep(string name, string expression)
        {
            var step = Add(name, KeyMix.Average("TongueOut"));

            step.Expression = expression;
            step.Directions[0].Strength = expression;
        }

        /// <summary>An input that goes from 0 to 1.</summary>
        public TrackingSource Add(string name, KeyMix mix) => AddDirections(name, 0, (1, mix));

        /// <summary>An input that goes from 0 to 1 and from 0 to -1.</summary>
        public void AddTwoWay(string name, KeyMix positive, KeyMix negative) => AddDirections(name, 0, (1, positive), (-1, negative));

        private TrackingSource AddDirections(string name, float neutral, params (float Value, KeyMix Mix)[] directions)
        {
            var source = new TrackingSource
            {
                Name = name,
                Neutral = neutral,
                Expression = neutral == 0 ? "" : VrcftSources.Number(neutral)
            };

            foreach (var (value, mix) in directions)
            {
                var strength = mix.ToExpression();

                source.Directions.Add(new SourceDirection
                {
                    Value = value,
                    Keys = mix.Keys,
                    Strength = strength
                });

                source.Expression = AddTerm(source.Expression, strength, value - neutral);
            }

            Sources[name] = source;

            return source;
        }

        /// <summary>Adds a direction to the text of the whole value.</summary>
        private static string AddTerm(string text, string strength, float range)
        {
            var isFullRange = Math.Abs(Math.Abs(range) - 1) < RangeTolerance;
            var term = isFullRange ? strength : $"{strength} * {VrcftSources.Number(Math.Abs(range))}";
            var isNegative = range < 0;

            if (text == "") return isNegative ? $"0 - {term}" : term;

            return text + (isNegative ? " - " : " + ") + term;
        }
    }
}
