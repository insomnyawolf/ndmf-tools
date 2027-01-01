using System;

namespace Inso.Core
{
    /// <summary>
    /// Warns in the inspector that the tool is experimental.
    /// Write it below [InsoHeader], they are drawn in that order.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public class InsoExperimentalAttribute : Attribute
    {
        private const string DefaultMessage = "This tool is experimental. Things may not always behave as expected and may break randomly.";

        public string Message { get; }

        public InsoExperimentalAttribute(string message = DefaultMessage) => Message = message;
    }
}
