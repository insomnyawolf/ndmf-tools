using System.Collections.Generic;
using UnityEngine;

namespace Inso.Tests
{
    internal static class TestMeshes
    {
        private const float FullWeight = 100;

        /// <summary>A triangle, every shape moves it.</summary>
        public static Mesh WithShapes(IEnumerable<string> shapeNames)
        {
            var mesh = new Mesh
            {
                name = "Test mesh",
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 },
            };

            var movement = new[] { Vector3.forward, Vector3.forward, Vector3.forward };

            foreach (var shapeName in shapeNames)
            {
                mesh.AddBlendShapeFrame(shapeName, FullWeight, movement, null, null);
            }

            return mesh;
        }
    }
}
