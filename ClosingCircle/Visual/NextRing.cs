using ClosingCircle.Core;
using ClosingCircle.Domain;
using ClosingCircle.Systems;
using UnityEngine;

// Where the closing circle is heading, painted on the ground once it starts moving, for admins and casters who turned it on.
// It fades in from the moment the close begins and stays until the circle arrives.

namespace ClosingCircle.Visual
{
    public static class NextRing
    {
        // The same cap as the preview's, for the same fill width drag.
        private const float RebuildEvery = 0.2f;

        private static readonly GroundRings Rings = new GroundRings();

        private static int _builtStage = -1;
        private static int _builtRevision = -1;
        private static int _builtShape = -1;
        private static float _nextBuildAt;

        public static void Reset()
        {
            Rings.Dispose();
            _builtStage = -1;
            _builtRevision = -1;
            _builtShape = -1;
            _nextBuildAt = 0f;
        }

        public static void Draw(float timeRemaining)
        {
            // The full preview already draws this stage among the rest.
            if (!CasterPreview.NextCircle || !AdminAccess.IsAdmin || PlanPreview.IsShowing) return;

            int index = PlanEvaluator.ActiveStageIndex(ZoneService.Plan, timeRemaining);
            if (index < 0) return;

            Stage stage = ZoneService.Plan.Stages[index];
            if (!stage.Resolved) return;

            if (IsStale(index) && (_builtStage != index || Time.unscaledTime >= _nextBuildAt)) Build(index, stage);

            Rings.Draw(ClientDisplay.Color, RingFade.FadeInAlpha(stage.FromTime - timeRemaining), CasterPreview.Fill);
        }

        private static bool IsStale(int index) =>
            _builtStage != index || _builtRevision != ZoneService.Revision ||
            _builtShape != CasterPreview.ShapeVersion;

        private static void Build(int index, Stage stage)
        {
            Rings.Clear();

            _builtStage = index;
            _builtRevision = ZoneService.Revision;
            _builtShape = CasterPreview.ShapeVersion;
            _nextBuildAt = Time.unscaledTime + RebuildEvery;

            var ring = new GroundRing(TerrainSampler.GetTerrainYAt, CasterPreview.FillWidth);
            Rings.Add(ring.Build(ZoneService.Shape, stage.Center, stage.Radius));
        }
    }
}
