using UnityEngine;

namespace Inso.Optimization
{
    internal sealed class ParameterFacts
    {
        public bool IsRead;

        /// <summary>
        /// Whether something can tell values below 0 apart from 0.
        /// When nothing can, losing them changes nothing.
        /// </summary>
        public bool IsSignRead;

        /// <summary>
        /// Whether a menu, component or animation sets or names it, so it can't just disappear.
        /// </summary>
        public bool IsNamed => HasKnownValues || UnknownReason != null;

        /// <summary>
        /// Why its values can't be known, or null when nothing stands in the way.
        /// </summary>
        public string UnknownReason { get; private set; }

        /// <summary>Whether something on the avatar sets it to values that are known.</summary>
        public bool HasKnownValues { get; private set; }

        /// <summary>
        /// Whether everything that sets it uses exactly 0 or 1, and nothing in between.
        /// </summary>
        public bool IsOnlyZeroOrOne { get; private set; } = true;

        // Every parameter can be at 0, so these start there
        public float Lowest { get; private set; }
        public float Highest { get; private set; }

        /// <summary>Whether a PhysBone sets it. Every player's game runs those by itself.</summary>
        public bool IsSetByPhysBone { get; private set; }

        /// <summary>
        /// Whether only contacts set it, and other players can calculate all of them.
        /// </summary>
        public bool IsSetOnlyBySharedContacts => IsSetByContact && !IsSetByLocalContact && !IsSetByAnythingElse;

        private bool IsSetByContact;
        private bool IsSetByLocalContact;
        private bool IsSetByAnythingElse;

        /// <summary>
        /// The highest whole number that an animator can tell apart from the ones below it.
        /// </summary>
        public int HighestCompared { get; private set; }

        public void AddValue(float value)
        {
            if (value != 0 && value != 1)
            {
                IsOnlyZeroOrOne = false;
            }

            IsSetByAnythingElse = true;
            Include(value, value);
        }

        public void AddRange(float lowest, float highest)
        {
            IsSetByAnythingElse = true;
            IncludeRange(lowest, highest);
        }

        /// <summary>A PhysBone sets it. All of their values stay between 0 and 1.</summary>
        public void AddPhysBone()
        {
            IsSetByPhysBone = true;
            IsSetByAnythingElse = true;
            IncludeRange(0, 1);
        }

        /// <summary>A contact sets it. All receiver types stay between 0 and 1.</summary>
        /// <param name="isLocal">whether other players can't calculate the same value.</param>
        public void AddContact(bool isLocal)
        {
            MarkContact(isLocal);
            IncludeRange(0, 1);
        }

        /// <summary>
        /// A contact sets it to a detail, such as a position or speed, which can be any number.
        /// </summary>
        public void AddContactDetail(bool isLocal, string reason)
        {
            MarkContact(isLocal);
            MarkUnknown(reason);
        }

        private void MarkContact(bool isLocal)
        {
            IsSetByContact = true;
            IsSetByLocalContact |= isLocal;
        }

        private void IncludeRange(float lowest, float highest)
        {
            IsOnlyZeroOrOne = false;
            Include(lowest, highest);
        }

        private void Include(float lowest, float highest)
        {
            HasKnownValues = true;
            Lowest = Mathf.Min(Lowest, lowest);
            Highest = Mathf.Max(Highest, highest);
        }

        /// <summary>It is set to something that can't be predicted.</summary>
        public void AddUnknown(string reason)
        {
            IsSetByAnythingElse = true;
            MarkUnknown(reason);
        }

        private void MarkUnknown(string reason)
        {
            UnknownReason ??= reason;
        }

        /// <summary>
        /// Values up to this one make a difference, even when only an app outside of
        /// VRChat sends them.
        /// </summary>
        public void AddCompared(int value) => HighestCompared = Mathf.Max(HighestCompared, value);
    }
}
