using System;
using System.Reflection;

public static partial class ModularAvatarReflection
{
    public static class ModularAvatarMenuInstallTarget
    {
        public static readonly Type Type;
        public static readonly FieldInfo InstallerField;

        static ModularAvatarMenuInstallTarget()
        {
            Type = Assembly.GetType("nadena.dev.modular_avatar.core.ModularAvatarMenuInstallTarget");

            InstallerField = Type.GetField("installer");
        }
    }
}

