using System;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.ndmf;
using nadena.dev.ndmf.runtime;
using UnityEngine;

namespace Inso.Optimization
{
    internal sealed class ReadBuildOptionsPass : Pass<ReadBuildOptionsPass>
    {
        protected override void Execute(BuildContext context)
        {
            var avatar = context.AvatarRootObject;
            var configs = AvatarSearch.ComponentsInBuild<AvatarOptimization>(avatar).ToArray();

            if (configs.Length == 0) return;

            if (configs.Length > 1)
            {
                var places = string.Join(", ", configs.Select(config => DescribePlace(avatar, config)));

                throw new InvalidOperationException($"'{avatar.name}' has {configs.Length} {nameof(AvatarOptimization)} components, but only one is allowed. They are on: {places}");
            }

            var options = context.GetState<BuildOptions>();

            options.Animator = configs[0].AnimatorConfig;
            options.Parameters = configs[0].ParameterConfig;
        }

        private static string DescribePlace(GameObject avatar, AvatarOptimization config)
        {
            if (config.gameObject == avatar) return "the avatar itself";

            var path = RuntimeUtil.RelativePath(avatar, config.gameObject);

            return $"'{path}'";
        }
    }
}
