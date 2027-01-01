namespace Inso.Optimization
{
    /// <summary>
    /// Keeps the options during the build, because their component is gone when the last passes run.
    /// </summary>
    internal sealed class BuildOptions
    {
        /// <summary>Everything is off when the avatar has no Avatar Optimization.</summary>
        public AnimatorConfig Animator = new();
        public ParameterReductionConfig Parameters = new();
    }
}
