using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Inso.AvatarCommon
{
    /// <summary>
    /// Reads and changes components through Unity's serialized data,
    /// which also works for types we can't reference.
    /// </summary>
    internal static class SerializedData
    {
        /// <summary>
        /// Every property, also inside lists that NDMF's own walker skips.
        /// The same object is reused for each step.
        /// </summary>
        public static IEnumerable<SerializedProperty> Properties(SerializedObject data)
        {
            var property = data.GetIterator();

            // The characters of a text are properties too, and there is no use for them
            while (property.Next(enterChildren: property.propertyType != SerializedPropertyType.String))
            {
                yield return property;
            }
        }

        /// <summary>The properties that can hold an asset or object.</summary>
        public static IEnumerable<SerializedProperty> ObjectProperties(SerializedObject data)
        {
            return Properties(data).Where(property => property.propertyType == SerializedPropertyType.ObjectReference);
        }

        /// <summary>Every text that is not empty, such as the names of parameters.</summary>
        public static IEnumerable<string> Texts(SerializedObject data)
        {
            foreach (var property in Properties(data))
            {
                if (property.propertyType != SerializedPropertyType.String) continue;

                if (!string.IsNullOrEmpty(property.stringValue))
                {
                    yield return property.stringValue;
                }
            }
        }

        /// <summary>
        /// A property that has to be there.
        /// Says what is missing where, instead of failing later on something empty.
        /// </summary>
        public static SerializedProperty Find(SerializedObject data, string path)
        {
            var owner = data.targetObject;

            return data.FindProperty(path)
                ?? throw new InvalidOperationException($"{owner.GetType().Name} '{owner.name}' has no property '{path}'.");
        }

        public static void SetReference(Component component, string path, Object asset)
        {
            using var data = new SerializedObject(component);

            Find(data, path).objectReferenceValue = asset;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
