using System;
using System.Runtime.CompilerServices;
using UnnamedUiToolkit;

namespace Inso.Core
{
    /// <summary>Warns in the inspector that the tool is experimental.</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public class InsoExperimentalAttribute : MessageAttribute
    {
        private const string DefaultMessage = "This tool is experimental. Things may not always behave as expected and may break randomly.";

        public InsoExperimentalAttribute(string message = DefaultMessage, [CallerLineNumber] int line = 0)
            : base(message, MessageLevel.Warning, line) { }
    }
}
