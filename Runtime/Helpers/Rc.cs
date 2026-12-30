using nadena.dev.modular_avatar.core;
using UnityEngine;

public abstract class ReactiveIComponent : AvatarTagComponent
{
    [SerializeField] private bool m_inverted = false;

    public bool Inverted
    {
        get => m_inverted;
        set => m_inverted = value;
    }

    internal ReactiveIComponent()
    {
    }
}