using UnityEditor.Animations;
using UnityEngine;

namespace Inso.AvatarCommon
{
    /// <summary>
    /// How strongly each child of a blend tree plays, following Unity's own blending rules.
    /// </summary>
    internal static class BlendTreeWeights
    {
        // Children closer together than this count as being at the same place
        private const float SamePlace = 1e-8f;

        // Dividing by less than this would only blow up rounding errors
        private const float NearlyZero = 1e-6f;

        // Closer to the center than this, a child has no direction
        private const float SmallestDistance = 1e-4f;

        /// <summary>The children around a direction, by index. Null where there is none.</summary>
        private struct Neighbours
        {
            public int? Center;
            public int? Left;
            public int? Right;
        }

        /// <summary>
        /// Blends the two children around the value. The children must be sorted by threshold.
        /// </summary>
        public static float[] OneDimensional(ChildMotion[] children, float value)
        {
            var weights = new float[children.Length];
            var last = children.Length - 1;

            if (value <= children[0].threshold)
            {
                weights[0] = 1;
                return weights;
            }

            for (var i = 1; i <= last; i++)
            {
                var from = children[i - 1].threshold;
                var to = children[i].threshold;

                if (value > to) continue;

                var progress = to - from < NearlyZero ? 1 : (value - from) / (to - from);

                weights[i - 1] = 1 - progress;
                weights[i] = progress;
                return weights;
            }

            weights[last] = 1;
            return weights;
        }

        /// <summary>
        /// Blends the two children on either side of the direction, and the one in the center.
        /// </summary>
        public static float[] SimpleDirectional(ChildMotion[] children, Vector2 point)
        {
            var weights = new float[children.Length];

            var neighbours = FindNeighbours(children, point);
            var hasNeighbour = neighbours.Left.HasValue || neighbours.Right.HasValue;
            var centerWeight = 1f;

            if (point.sqrMagnitude > SamePlace && hasNeighbour)
            {
                centerWeight = WeighNeighbours(children, point, neighbours, weights);
            }

            if (neighbours.Center is { } center)
            {
                weights[center] += centerWeight;
                return weights;
            }

            // Without a child in the center, all of them share its weight
            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] += centerWeight / weights.Length;
            }

            return weights;
        }

        private static Neighbours FindNeighbours(ChildMotion[] children, Vector2 point)
        {
            var neighbours = new Neighbours();
            var closestLeft = float.MinValue;
            var closestRight = float.MinValue;

            for (var i = 0; i < children.Length; i++)
            {
                var direction = children[i].position;

                if (direction.sqrMagnitude < SamePlace)
                {
                    neighbours.Center ??= i;
                    continue;
                }

                direction.Normalize();

                var closeness = Vector2.Dot(direction, point);
                var isLeft = Cross(direction, point) > 0;

                if (isLeft && closeness > closestLeft)
                {
                    closestLeft = closeness;
                    neighbours.Left = i;
                }

                if (!isLeft && closeness > closestRight)
                {
                    closestRight = closeness;
                    neighbours.Right = i;
                }
            }

            return neighbours;
        }

        /// <summary>
        /// Sets the weights of the neighbours and returns what is left for the center.
        /// </summary>
        private static float WeighNeighbours(ChildMotion[] children, Vector2 point, Neighbours neighbours, float[] weights)
        {
            if (neighbours.Left is { } left && neighbours.Right is { } right)
            {
                var leftPosition = children[left].position;
                var rightPosition = children[right].position;
                var area = Cross(leftPosition, rightPosition);
                var isInLine = Mathf.Abs(area) <= NearlyZero;

                if (!isInLine)
                {
                    var leftWeight = Mathf.Max(0, Cross(point, rightPosition) / area);
                    var rightWeight = Mathf.Max(0, Cross(leftPosition, point) / area);
                    var total = Mathf.Max(1, leftWeight + rightWeight);

                    weights[left] = leftWeight / total;
                    weights[right] = rightWeight / total;

                    return 1 - weights[left] - weights[right];
                }
            }

            // Only one side has a child, or both are in line with the center
            return WeighNearest(children, point, neighbours, weights);
        }

        /// <summary>
        /// Sets the weight of the nearest neighbour only, and returns what is left for the center.
        /// </summary>
        private static float WeighNearest(ChildMotion[] children, Vector2 point, Neighbours neighbours, float[] weights)
        {
            var nearest = NearestNeighbour(children, point, neighbours);
            var position = children[nearest].position;

            weights[nearest] = Mathf.Clamp01(Vector2.Dot(point, position) / position.sqrMagnitude);

            return 1 - weights[nearest];
        }

        /// <summary>At least one side must have a child.</summary>
        private static int NearestNeighbour(ChildMotion[] children, Vector2 point, Neighbours neighbours)
        {
            if (!(neighbours.Left is { } left)) return neighbours.Right.Value;
            if (!(neighbours.Right is { } right)) return left;

            var leftCloseness = Vector2.Dot(children[left].position.normalized, point);
            var rightCloseness = Vector2.Dot(children[right].position.normalized, point);

            return leftCloseness > rightCloseness ? left : right;
        }

        /// <summary>
        /// Unity's freeform blending. Directional trees compare angle and distance from the center
        /// instead of x and y.
        /// </summary>
        public static float[] Freeform(ChildMotion[] children, Vector2 point, bool isDirectional)
        {
            var weights = new float[children.Length];
            var total = 0f;

            for (var i = 0; i < children.Length; i++)
            {
                weights[i] = FreeformWeight(children, i, point, isDirectional);
                total += weights[i];
            }

            if (total <= NearlyZero) return weights;

            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] /= total;
            }

            return weights;
        }

        /// <summary>
        /// A child is at full weight on its own place, and at zero on the place of any other child.
        /// </summary>
        private static float FreeformWeight(ChildMotion[] children, int index, Vector2 point, bool isDirectional)
        {
            var from = children[index].position;
            var weight = 1f;

            foreach (var other in children)
            {
                var to = other.position;
                var toOther = to - from;
                var toPoint = point - from;

                if (toOther.sqrMagnitude < SamePlace) continue;

                if (isDirectional)
                {
                    ToDirectional(from, to, point, out toOther, out toPoint);
                }

                var progress = Vector2.Dot(toPoint, toOther) / toOther.sqrMagnitude;

                weight = Mathf.Min(weight, Mathf.Clamp01(1 - progress));
            }

            return weight;
        }

        /// <summary>
        /// Turns the steps to another child and to the point into a difference in distance (x)
        /// and in angle (y).
        /// </summary>
        private static void ToDirectional(Vector2 from, Vector2 to, Vector2 point, out Vector2 toOther, out Vector2 toPoint)
        {
            var fromDistance = from.magnitude;
            var toDistance = to.magnitude;
            var averageDistance = (fromDistance + toDistance) / 2;

            // The center has no direction, so there is no angle to compare
            var hasAngle = fromDistance > SmallestDistance && toDistance > SmallestDistance;
            var otherAngle = hasAngle ? Turn(from, to) : 0;
            var pointAngle = !hasAngle || point.sqrMagnitude < SamePlace ? otherAngle : Turn(from, point);

            toOther = new Vector2((toDistance - fromDistance) / averageDistance, otherAngle);
            toPoint = new Vector2((point.magnitude - fromDistance) / averageDistance, pointAngle);
        }

        /// <summary>The angle between two directions. Unity counts it twice.</summary>
        private static float Turn(Vector2 from, Vector2 to) => Vector2.SignedAngle(from, to) * Mathf.Deg2Rad * 2;

        private static float Cross(Vector2 first, Vector2 second) => first.x * second.y - first.y * second.x;
    }
}
