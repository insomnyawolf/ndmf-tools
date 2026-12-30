using System;

/// <summary>Title shown on top of the inspector.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public class InsoHeaderAttribute : Attribute
{
    public string Title { get; }
    public string Description { get; set; }

    public InsoHeaderAttribute(string title) => Title = title;
}
