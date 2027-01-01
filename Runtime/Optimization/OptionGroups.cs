using System.Runtime.CompilerServices;
using UnnamedUiToolkit;

namespace Inso.Optimization
{
    /// <summary>Starts the options that everyone can use.</summary>
    public class SafeOptionsAttribute : GroupAttribute
    {
        public SafeOptionsAttribute([CallerLineNumber] int line = 0) : base("Safe", line)
        {
            Tooltip = "You shouldn't notice any difference on your avatar.";
            Accent = "#59C08A";
        }
    }

    /// <summary>Starts the options that can change something on the avatar.</summary>
    public class AggressiveOptionsAttribute : GroupAttribute
    {
        public AggressiveOptionsAttribute([CallerLineNumber] int line = 0) : base("Aggressive", line)
        {
            Tooltip = "These save more, but can change how your avatar looks or works. Check it after turning them on.";
            Accent = "#FF5947";
        }
    }
}
