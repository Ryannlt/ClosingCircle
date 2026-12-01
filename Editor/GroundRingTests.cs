using ClosingCircle.Domain;
using NUnit.Framework;
using UnityEngine;

namespace ClosingCircle.Tests
{
    public class GroundRingTests
    {
        private const float Ground = 12f;
        private const float FillWidth = 10f;
        private static readonly Vector2 Center = new Vector2(30f, -20f);

        private static GroundRingMesh Build(float radius, float fillWidth = FillWidth, int sides = ZoneShape.CircleSides) =>
            new GroundRing(_ => Ground, fillWidth).Build(new ZoneShape { Sides = sides }, Center, radius);

        // Two rows for the line, then one more for every meter of fill after the first.
        private static int Rows(float fillWidth) => 2 + GroundRing.FillRows(fillWidth) + 1;

        [Test]
        public void EveryRowLinesUpPointForPoint()
        {
            GroundRingMesh mesh = Build(100f);
            int rows = Rows(FillWidth);

            Assert.AreEqual(0, mesh.Vertices.Count % rows);
            int points = mesh.Vertices.Count / rows;
            Assert.AreEqual(points * 6, mesh.LineTriangles.Count);
            Assert.AreEqual(points * 6 * GroundRing.FillRows(FillWidth), mesh.FillTriangles.Count);
        }

        [Test]
        public void TheLineIsSolidAndTheFillFadesToNothingInSteps()
        {
            GroundRingMesh mesh = Build(100f);
            int points = mesh.Vertices.Count / Rows(FillWidth);
            int fillRows = GroundRing.FillRows(FillWidth);

            Assert.AreEqual(1f, mesh.Colors[0].a, 0.0001f);
            Assert.AreEqual(1f, mesh.Colors[points].a, 0.0001f);
            for (int row = 0; row <= fillRows; row++)
                Assert.AreEqual(1f - (float)row / fillRows, mesh.Colors[(2 + row) * points].a, 0.0001f);
        }

        // A fill row every meter, so the terrain can bend between them rather than under a single wide band.
        [Test]
        public void FillRowsAreNoFurtherApartThanTheSpacing()
        {
            Assert.AreEqual(0, GroundRing.FillRows(0f));
            Assert.AreEqual(1, GroundRing.FillRows(0.4f));
            Assert.AreEqual(10, GroundRing.FillRows(10f));
            Assert.AreEqual(11, GroundRing.FillRows(10.5f));
        }

        [Test]
        public void NoFillDrawsOnlyTheLine()
        {
            GroundRingMesh mesh = Build(100f, fillWidth: 0f);

            Assert.IsEmpty(mesh.FillTriangles);
            Assert.AreEqual(0, mesh.Vertices.Count % 2);
        }

        // The paint sits on the ground it was given, lifted just clear of it.
        [Test]
        public void EveryPointFollowsTheGround()
        {
            foreach (Vector3 point in Build(60f).Vertices)
                Assert.AreEqual(Ground + GroundRing.Lift, point.y, 0.0001f);
        }

        // Nothing is painted outside the zone, so the line reads as the edge rather than beyond it.
        [Test]
        public void NothingIsDrawnOutsideTheZone()
        {
            var shape = new ZoneShape { Sides = 6 };
            GroundRingMesh mesh = Build(80f, sides: 6);

            foreach (Vector3 point in mesh.Vertices)
                Assert.IsTrue(shape.Contains(Center, 80.01f, new Vector2(point.x, point.z)), point.ToString());
        }

        [Test]
        public void AFillWiderThanTheRingStopsAtItsMiddle()
        {
            foreach (Vector3 point in Build(4f, fillWidth: 40f).Vertices)
                Assert.LessOrEqual(Vector2.Distance(Center, new Vector2(point.x, point.z)), 4.1f);
        }

        [Test]
        public void PointsAreNoFurtherApartThanTheSpacing()
        {
            Vector2[] corners = new ZoneShape { Sides = 4 }.Vertices(Vector2.zero, 50f);
            var outline = GroundRing.Outline(corners, GroundRing.StepsPerEdge(corners));

            for (int i = 0; i < outline.Count; i++)
            {
                float gap = Vector2.Distance(outline[i], outline[(i + 1) % outline.Count]);
                Assert.LessOrEqual(gap, GroundRing.PointSpacing + 0.0001f);
            }
        }
    }

    public class RingFadeTests
    {
        [Test]
        public void ATimedPreviewFadesOverItsLastFiveSeconds()
        {
            Assert.AreEqual(1f, RingFade.TimedAlpha(30f), 0.0001f);
            Assert.AreEqual(1f, RingFade.TimedAlpha(5f), 0.0001f);
            Assert.AreEqual(0.5f, RingFade.TimedAlpha(2.5f), 0.0001f);
            Assert.AreEqual(0f, RingFade.TimedAlpha(0f), 0.0001f);
            Assert.AreEqual(0f, RingFade.TimedAlpha(-4f), 0.0001f);
        }

        [Test]
        public void TheNextRingFadesInOverFiveSecondsFromTheStartOfTheClose()
        {
            Assert.AreEqual(0f, RingFade.FadeInAlpha(0f), 0.0001f);
            Assert.AreEqual(0.5f, RingFade.FadeInAlpha(2.5f), 0.0001f);
            Assert.AreEqual(1f, RingFade.FadeInAlpha(10f), 0.0001f);
        }
    }
}
