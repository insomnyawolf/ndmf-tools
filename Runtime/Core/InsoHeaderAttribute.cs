using System;
using System.Runtime.CompilerServices;
using UnnamedUiToolkit;

namespace Inso.Core
{
    /// <summary>The band on top of the inspector that makes our components easy to spot.</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public class InsoHeaderAttribute : BannerAttribute
    {
        // So people know where a component comes from when they find it on an avatar
        private const string PackageName = "Inso Tools";

        // Based on the tail of my avatar this is a tiny easter egg i guess \:D/
        // The colors of the Manuka tail, from the root to the tips.
        // The band has its own background, so these work with the light and the dark theme
        private const string Fur = "#505051";
        private const string Purple = "#C19BFF";
        private const string Tip = "#E2DCEB";

        // The glow of the tail, without the extra brightness it has on the avatar
        private const string Glow = "#FF5947";

        public InsoHeaderAttribute(string title, [CallerLineNumber] int line = 0) : base(title, line)
        {
            Tag = PackageName;

            // Without an icon until there is one we like
            Background = Fur;
            Accent = Glow;
            TitleColor = Purple;
            DescriptionColor = Tip;
        }
    }
}
