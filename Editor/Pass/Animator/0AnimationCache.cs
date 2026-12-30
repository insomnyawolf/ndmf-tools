using nadena.dev.ndmf.animator;
using UnityEditor;

public static class AnimationCache
{
    public static VirtualClip CreateEmptyClip()
    {
        var clip = VirtualClip.Create("Empty");

        clip.Settings = new AnimationClipSettings { loopTime = false };

        return clip;
    }
}
