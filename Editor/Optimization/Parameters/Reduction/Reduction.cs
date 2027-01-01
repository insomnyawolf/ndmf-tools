namespace Inso.Optimization
{
    internal enum ReductionKind
    {
        None,

        Remove,

        /// <summary>Stays in the list, but is no longer sent to other players.</summary>
        StopSyncing,

        ToBool,

        /// <summary>A whole number with fewer bits.</summary>
        FewerBits,

        /// <summary>A float from 0 to 1 instead of from -1 to 1.</summary>
        Unsigned
    }

    internal sealed class Reduction
    {
        public readonly ReductionKind Kind;
        public readonly string Reason;

        /// <summary>Only for kinds that stay numbers.</summary>
        public readonly int BitWidth;

        public Reduction(ReductionKind kind, string reason, int bitWidth = 0)
        {
            Kind = kind;
            Reason = reason;
            BitWidth = bitWidth;
        }

        public static Reduction Keep(string reason) => new Reduction(ReductionKind.None, reason);
    }
}
