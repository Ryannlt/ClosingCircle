using System.Collections.Generic;
using UnityEngine;

// Midpoint is the Team answer: each side's center of mass, then the point between them, so twenty against five gets the same answer as five against five.
// Centroid is the Players answer, and it lets the larger side drag the zone on purpose.

namespace ClosingCircle.Domain
{
    public static class CenterOfMass
    {
        public static Vector2 Midpoint(IList<Vector2> one, IList<Vector2> two, Vector2 fallback)
        {
            bool hasOne = one != null && one.Count > 0;
            bool hasTwo = two != null && two.Count > 0;

            if (hasOne && hasTwo) return (Centroid(one) + Centroid(two)) * 0.5f;

            // One side wiped or not yet spawned is still better information than no information.
            if (hasOne) return Centroid(one);
            if (hasTwo) return Centroid(two);

            return fallback;
        }

        public static Vector2 Centroid(IList<Vector2> points)
        {
            if (points == null || points.Count == 0) return Vector2.zero;

            Vector2 sum = Vector2.zero;
            for (int i = 0; i < points.Count; i++) sum += points[i];

            return sum / points.Count;
        }
    }
}
