//using nadena.dev.modular_avatar.core;
//using System;
//using System.Collections.Generic;
//using UnityEngine;

//[HelpURL("")]
//[AddComponentMenu("Inso/Behavior Toggle")]
//public class ToggleBehaviour : ReactiveIComponent
//{
//    [field: SerializeField]
//    public List<ToggledBehaviour> Objects { get; set; } = new List<ToggledBehaviour>();

//    protected override void OnValidate()
//    {
//        UpdateRefs();
//        base.OnValidate();
//    }

//    private void UpdateRefs()
//    {
//        foreach (var obj in Objects)
//        {
//            obj.AvatarBehaviourReference.Update();
//        }
//    }

//    public override void ResolveReferences()
//    {
//        foreach (var obj in Objects)
//        {
//            obj.AvatarBehaviourReference.Get(this);
//        }
//    }
//}

//[Serializable]
//public struct ToggledBehaviour
//{
//    [field: SerializeField]
//    public AvatarBehaviourReference AvatarBehaviourReference;

//    public bool Active;
//}

//[Serializable]
//public class AvatarBehaviourReference : AvatarObjectReference
//{
//    [SerializeField] internal Behaviour targetBehaviour;
//    internal Behaviour _CachedtargetBehaviour;
//    public Type Type;
//    public int Index;

//    internal AvatarBehaviourReference(Behaviour beh)
//    {
//        Set(beh);
//    }

//    internal void Update()
//    {
//        Set(targetBehaviour);
//    }

//    internal void Set(Behaviour beh)
//    {
//        if (_CachedtargetBehaviour == targetBehaviour)
//        {
//            return;
//        }

//        _CachedtargetBehaviour = targetBehaviour;

//        if (beh == null)
//        {
//            base.Set(null);
//            Type = null;
//            Index = -1;
//            return;
//        }

//        var go = beh.gameObject;

//        base.Set(go);

//        var value = beh;

//        Type = value.GetType();

//        var vbs = go.GetComponents(Type);

//        Index = Array.IndexOf(vbs, value);
//    }

//    new internal Behaviour Get(Component container)
//    {
//        var go = container.gameObject;

//        var b = GetInternal(go);

//        return b;
//    }

//    internal Behaviour GetInternal(GameObject go)
//    {
//        if (Type == null)
//        {
//            return null;
//        }

//        var behaviours = go.GetComponents(Type);

//        if (behaviours.Length - 1 < Index)
//        {
//            return null;
//        }

//        var b = behaviours[Index] as Behaviour;

//        targetBehaviour = b;
//        _CachedtargetBehaviour = b;

//        return b;
//    }

//    public override bool Equals(object obj)
//    {
//        if (obj is not AvatarBehaviourReference abr)
//        {
//            return false;
//        }

//        if (ReferenceEquals(this, obj)) return true;

//        return Equals((AvatarObjectReference)obj);
//    }
//}