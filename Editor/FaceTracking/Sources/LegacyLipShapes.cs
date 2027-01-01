namespace Inso.FaceTracking
{
    /// <summary>The lip shapes of SRanipal, which VRCFT still sends for old avatars.</summary>
    internal static class LegacyLipShapes
    {
        // SRanipal's shapes, made of the native keys that replace them
        private static readonly KeyMix JawOpen = KeyMix.Average("JawOpen");
        private static readonly KeyMix Ape = KeyMix.Average("MouthClosed");
        private static readonly KeyMix Overlay = KeyMix.Average("MouthRaiserLower");
        private static readonly KeyMix Pout = KeyMix.BothSides("LipPuckerUpper", "LipPuckerLower");

        private static readonly KeyMix UpperInside = KeyMix.BothSides("LipSuckUpper");
        private static readonly KeyMix LowerInside = KeyMix.BothSides("LipSuckLower");
        private static readonly KeyMix UpperOverturn = KeyMix.BothSides("LipFunnelUpper");
        private static readonly KeyMix LowerOverturn = KeyMix.BothSides("LipFunnelLower");
        private static readonly KeyMix Overturn = KeyMix.BothSides("LipFunnelUpper", "LipFunnelLower");

        private static readonly KeyMix UpperUpRight = KeyMix.Average("MouthUpperUpRight");
        private static readonly KeyMix UpperUpLeft = KeyMix.Average("MouthUpperUpLeft");
        private static readonly KeyMix UpperUp = KeyMix.BothSides("MouthUpperUp");
        private static readonly KeyMix LowerDownRight = KeyMix.Average("MouthLowerDownRight");
        private static readonly KeyMix LowerDownLeft = KeyMix.Average("MouthLowerDownLeft");
        private static readonly KeyMix LowerDown = KeyMix.BothSides("MouthLowerDown");

        private static readonly KeyMix SmileRight = KeyMix.Smile("Right");
        private static readonly KeyMix SmileLeft = KeyMix.Smile("Left");
        private static readonly KeyMix Smile = KeyMix.AverageOf(SmileRight, SmileLeft);

        private static readonly KeyMix PuffRight = KeyMix.Average("CheekPuffRight");
        private static readonly KeyMix PuffLeft = KeyMix.Average("CheekPuffLeft");
        private static readonly KeyMix Puff = KeyMix.BothSides("CheekPuff");
        private static readonly KeyMix CheekSuck = KeyMix.BothSides("CheekSuck");

        // For a few parameters, VRCFT sends the strongest shape instead of the average
        private static readonly KeyMix StrongestUpperUp = KeyMix.StrongestSide("MouthUpperUp");
        private static readonly KeyMix StrongestLowerDown = KeyMix.StrongestSide("MouthLowerDown");
        private static readonly KeyMix StrongestInside = KeyMix.StrongestSide("LipSuckUpper", "LipSuckLower");
        private static readonly KeyMix StrongestOverturn = KeyMix.StrongestSide("LipFunnelUpper", "LipFunnelLower");
        private static readonly KeyMix StrongestPuff = KeyMix.StrongestSide("CheekPuff");
        private static readonly KeyMix StrongestCheekSuck = KeyMix.StrongestSide("CheekSuck");

        public static void AddTo(VrcftSourceTable table)
        {
            AddRenamed(table);
            AddMouthAndCheeks(table);
            AddJawOpen(table);
            AddUpperUp(table);
            AddLowerDown(table);
            AddSmile(table);
            AddPuff(table);
        }

        /// <summary>Shapes that have another name in Unified Expressions.</summary>
        private static void AddRenamed(VrcftSourceTable table)
        {
            table.Add("MouthApeShape", Ape);
            table.Add("MouthLowerOverlay", Overlay);
            table.Add("MouthPout", Pout);
            table.Add("MouthUpperInside", UpperInside);
            table.Add("MouthLowerInside", LowerInside);
            table.Add("MouthUpperOverturn", UpperOverturn);
            table.Add("MouthLowerOverturn", LowerOverturn);
        }

        private static void AddMouthAndCheeks(VrcftSourceTable table)
        {
            table.AddTwoWay("MouthUpper", KeyMix.Average("MouthUpperRight"), KeyMix.Average("MouthUpperLeft"));
            table.AddTwoWay("MouthLower", KeyMix.Average("MouthLowerRight"), KeyMix.Average("MouthLowerLeft"));
            table.AddTwoWay("PuffSuckRight", PuffRight, CheekSuck);
            table.AddTwoWay("PuffSuckLeft", PuffLeft, CheekSuck);
            table.AddTwoWay("PuffSuck", StrongestPuff, StrongestCheekSuck);
            table.AddTwoWay("MouthUpperInsideOverturn", UpperInside, UpperOverturn);
            table.AddTwoWay("MouthLowerInsideOverturn", LowerInside, LowerOverturn);
        }

        private static void AddJawOpen(VrcftSourceTable table)
        {
            table.AddTwoWay("JawOpenApe", JawOpen, Ape);
            table.AddTwoWay("JawOpenPuff", JawOpen, Puff);
            table.AddTwoWay("JawOpenPuffRight", JawOpen, PuffRight);
            table.AddTwoWay("JawOpenPuffLeft", JawOpen, PuffLeft);
            table.AddTwoWay("JawOpenSuck", JawOpen, CheekSuck);
            table.AddTwoWay("JawOpenForward", JawOpen, KeyMix.Average("JawForward"));
            table.AddTwoWay("JawOpenOverlay", JawOpen, Overlay);
        }

        private static void AddUpperUp(VrcftSourceTable table)
        {
            table.AddTwoWay("MouthUpperUpRightUpperInside", UpperUpRight, UpperInside);
            table.AddTwoWay("MouthUpperUpRightPuffRight", UpperUpRight, PuffRight);
            table.AddTwoWay("MouthUpperUpRightApe", UpperUpRight, Ape);
            table.AddTwoWay("MouthUpperUpRightPout", UpperUpRight, Pout);
            table.AddTwoWay("MouthUpperUpRightOverlay", UpperUpRight, Overlay);
            table.AddTwoWay("MouthUpperUpRightSuck", UpperUpRight, CheekSuck);
            table.AddTwoWay("MouthUpperUpLeftUpperInside", UpperUpLeft, UpperInside);
            table.AddTwoWay("MouthUpperUpLeftPuffLeft", UpperUpLeft, PuffLeft);
            table.AddTwoWay("MouthUpperUpLeftApe", UpperUpLeft, Ape);
            table.AddTwoWay("MouthUpperUpLeftPout", UpperUpLeft, Pout);
            table.AddTwoWay("MouthUpperUpLeftOverlay", UpperUpLeft, Overlay);
            table.AddTwoWay("MouthUpperUpLeftSuck", UpperUpLeft, CheekSuck);
            table.AddTwoWay("MouthUpperUpUpperInside", UpperUp, UpperInside);
            table.AddTwoWay("MouthUpperUpInside", StrongestUpperUp, StrongestInside);
            table.AddTwoWay("MouthUpperUpPuff", UpperUp, Puff);
            table.AddTwoWay("MouthUpperUpPuffLeft", UpperUp, PuffLeft);
            table.AddTwoWay("MouthUpperUpPuffRight", UpperUp, PuffRight);
            table.AddTwoWay("MouthUpperUpApe", UpperUp, Ape);
            table.AddTwoWay("MouthUpperUpPout", UpperUp, Pout);
            table.AddTwoWay("MouthUpperUpOverlay", UpperUp, Overlay);
            table.AddTwoWay("MouthUpperUpSuck", UpperUp, CheekSuck);
        }

        private static void AddLowerDown(VrcftSourceTable table)
        {
            table.AddTwoWay("MouthLowerDownRightLowerInside", LowerDownRight, LowerInside);
            table.AddTwoWay("MouthLowerDownRightPuffRight", LowerDownRight, PuffRight);
            table.AddTwoWay("MouthLowerDownRightApe", LowerDownRight, Ape);
            table.AddTwoWay("MouthLowerDownRightPout", LowerDownRight, Pout);
            table.AddTwoWay("MouthLowerDownRightOverlay", LowerDownRight, Overlay);
            table.AddTwoWay("MouthLowerDownRightSuck", LowerDownRight, CheekSuck);
            table.AddTwoWay("MouthLowerDownLeftLowerInside", LowerDownLeft, LowerInside);
            table.AddTwoWay("MouthLowerDownLeftPuffLeft", LowerDownLeft, PuffLeft);
            table.AddTwoWay("MouthLowerDownLeftApe", LowerDownLeft, Ape);
            table.AddTwoWay("MouthLowerDownLeftPout", LowerDownLeft, Pout);
            table.AddTwoWay("MouthLowerDownLeftOverlay", LowerDownLeft, Overlay);
            table.AddTwoWay("MouthLowerDownLeftSuck", LowerDownLeft, CheekSuck);
            table.AddTwoWay("MouthLowerDownLowerInside", LowerDown, LowerInside);
            table.AddTwoWay("MouthLowerDownInside", StrongestLowerDown, StrongestInside);
            table.AddTwoWay("MouthLowerDownPuff", LowerDown, Puff);
            table.AddTwoWay("MouthLowerDownPuffLeft", LowerDown, PuffLeft);
            table.AddTwoWay("MouthLowerDownPuffRight", LowerDown, PuffRight);
            table.AddTwoWay("MouthLowerDownApe", LowerDown, Ape);
            table.AddTwoWay("MouthLowerDownPout", LowerDown, Pout);
            table.AddTwoWay("MouthLowerDownOverlay", LowerDown, Overlay);
            table.AddTwoWay("MouthLowerDownSuck", LowerDown, CheekSuck);
        }

        private static void AddSmile(VrcftSourceTable table)
        {
            table.AddTwoWay("SmileRightUpperOverturn", SmileRight, UpperOverturn);
            table.AddTwoWay("SmileRightLowerOverturn", SmileRight, LowerOverturn);
            table.AddTwoWay("SmileRightOverturn", SmileRight, Overturn);
            table.AddTwoWay("SmileRightApe", SmileRight, Ape);
            table.AddTwoWay("SmileRightOverlay", SmileRight, Overlay);
            table.AddTwoWay("SmileRightPout", SmileRight, Pout);
            table.AddTwoWay("SmileLeftUpperOverturn", SmileLeft, UpperOverturn);
            table.AddTwoWay("SmileLeftLowerOverturn", SmileLeft, LowerOverturn);
            table.AddTwoWay("SmileLeftOverturn", SmileLeft, Overturn);
            table.AddTwoWay("SmileLeftApe", SmileLeft, Ape);
            table.AddTwoWay("SmileLeftOverlay", SmileLeft, Overlay);
            table.AddTwoWay("SmileLeftPout", SmileLeft, Pout);
            table.AddTwoWay("SmileUpperOverturn", Smile, UpperOverturn);
            table.AddTwoWay("SmileLowerOverturn", Smile, LowerOverturn);
            table.AddTwoWay("SmileOverturn", Smile, Overturn);
            table.AddTwoWay("SmileApe", Smile, Ape);
            table.AddTwoWay("SmileOverlay", Smile, Overlay);
            table.AddTwoWay("SmilePout", Smile, Pout);
        }

        private static void AddPuff(VrcftSourceTable table)
        {
            table.AddTwoWay("PuffRightUpperOverturn", PuffRight, UpperOverturn);
            table.AddTwoWay("PuffRightLowerOverturn", PuffRight, LowerOverturn);
            table.AddTwoWay("PuffRightOverturn", PuffRight, StrongestOverturn);
            table.AddTwoWay("PuffLeftUpperOverturn", PuffLeft, UpperOverturn);
            table.AddTwoWay("PuffLeftLowerOverturn", PuffLeft, LowerOverturn);
            table.AddTwoWay("PuffLeftOverturn", PuffLeft, StrongestOverturn);
            table.AddTwoWay("PuffUpperOverturn", Puff, UpperOverturn);
            table.AddTwoWay("PuffLowerOverturn", Puff, LowerOverturn);
            table.AddTwoWay("PuffOverturn", StrongestPuff, StrongestOverturn);
        }
    }
}
