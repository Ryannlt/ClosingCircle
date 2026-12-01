using System;
using System.Collections.Generic;
using UnityEngine;

// A stage painted flat on the ground: a thin solid line along its edge, with a tint fading inward from it.
// Vertex colors are white with the shape's alpha, so the caller tints and fades the ring through its materials without a rebuild.
// The line and the tint are separate submeshes, so the tint's strength is a material setting too.

namespace ClosingCircle.Domain
{
    public readonly struct RingRow
    {
        public readonly int Start;
        public readonly int Count;

        public RingRow(int start, int count)
        {
            Start = start;
            Count = count;
        }
    }

    public sealed class GroundRingMesh
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> LineTriangles = new List<int>();
        public readonly List<int> FillTriangles = new List<int>();

        public RingRow AddRow(List<Vector3> points, float alpha)
        {
            var row = new RingRow(Vertices.Count, points.Count);
            var color = new Color(1f, 1f, 1f, alpha);

            for (int i = 0; i < points.Count; i++)
            {
                Vertices.Add(points[i]);
                Colors.Add(color);
            }

            return row;
        }

        // Two closed rows of the same length become a band of quads.
        public static void Connect(List<int> triangles, RingRow outer, RingRow inner)
        {
            for (int i = 0; i < outer.Count; i++)
            {
                int next = (i + 1) % outer.Count;
                triangles.Add(outer.Start + i);
                triangles.Add(inner.Start + i);
                triangles.Add(inner.Start + next);
                triangles.Add(outer.Start + i);
                triangles.Add(inner.Start + next);
                triangles.Add(outer.Start + next);
            }
        }
    }

    public sealed class GroundRing
    {
        public const float LineWidth = 0.3f;

        // A point every meter, along the edge and across the fill, so the paint bends with the terrain's own detail.
        public const float PointSpacing = 1f;

        // Keeps the paint above the terrain between two sampled points.
        public const float Lift = 0.15f;

        private readonly Func<Vector2, float> _groundAt;
        private readonly float _fillWidth;

        // Fill width is how far in from the line the tint reaches, in meters.
        public GroundRing(Func<Vector2, float> groundAt, float fillWidth)
        {
            _groundAt = groundAt;
            _fillWidth = Mathf.Max(fillWidth, 0f);
        }

        // A row of the fill every point spacing, so its alpha ramps down in steps the terrain can bend between.
        public static int FillRows(float width) => width <= 0f ? 0 : Mathf.Max(1, Mathf.CeilToInt(width / PointSpacing));

        public GroundRingMesh Build(ZoneShape shape, Vector2 center, float radius)
        {
            var frame = new Frame(shape, center, StepsPerEdge(shape.Vertices(center, radius)));
            float lineInner = Mathf.Max(radius - LineWidth, 0f);
            var mesh = new GroundRingMesh();
            RingRow edge = mesh.AddRow(Row(frame, radius), 1f);
            RingRow line = mesh.AddRow(Row(frame, lineInner), 1f);
            GroundRingMesh.Connect(mesh.LineTriangles, edge, line);

            AddFill(mesh, frame, lineInner);
            return mesh;
        }

        // A fill wider than the ring stops at its middle.
        private void AddFill(GroundRingMesh mesh, Frame frame, float from)
        {
            float width = Mathf.Min(_fillWidth, from);
            int rows = FillRows(width);
            if (rows == 0) return;

            RingRow previous = mesh.AddRow(Row(frame, from), 1f);
            for (int i = 1; i <= rows; i++)
            {
                float share = (float)i / rows;
                RingRow next = mesh.AddRow(Row(frame, from - width * share), 1f - share);
                GroundRingMesh.Connect(mesh.FillTriangles, previous, next);
                previous = next;
            }
        }

        // Every row of one ring gets the outer edge's point counts, so the rows line up point for point.
        public static int[] StepsPerEdge(Vector2[] corners)
        {
            var steps = new int[corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                float length = Vector2.Distance(corners[i], corners[(i + 1) % corners.Length]);
                steps[i] = Mathf.Max(1, Mathf.CeilToInt(length / PointSpacing));
            }

            return steps;
        }

        // Each edge's end is the next edge's start, so it is left out.
        public static List<Vector2> Outline(Vector2[] corners, int[] steps)
        {
            var points = new List<Vector2>(Total(steps));
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 next = corners[(i + 1) % corners.Length];
                for (int step = 0; step < steps[i]; step++)
                    points.Add(Vector2.Lerp(corners[i], next, (float)step / steps[i]));
            }

            return points;
        }

        private List<Vector3> Row(Frame frame, float radius)
        {
            List<Vector2> points = Outline(frame.Shape.Vertices(frame.Center, radius), frame.Steps);
            var row = new List<Vector3>(points.Count);
            for (int i = 0; i < points.Count; i++)
                row.Add(new Vector3(points[i].x, _groundAt(points[i]) + Lift, points[i].y));

            return row;
        }

        private readonly struct Frame
        {
            public readonly ZoneShape Shape;
            public readonly Vector2 Center;
            public readonly int[] Steps;

            public Frame(ZoneShape shape, Vector2 center, int[] steps)
            {
                Shape = shape;
                Center = center;
                Steps = steps;
            }
        }

        private static int Total(int[] steps)
        {
            int total = 0;
            for (int i = 0; i < steps.Length; i++) total += steps[i];
            return total;
        }
    }
}
