using ClosingCircle.Core;
using ClosingCircle.Domain;
using ClosingCircle.Systems;
using UnityEngine;

// Only stages whose center has been decided are drawn, so nothing is guessed at.

namespace ClosingCircle.Visual
{
    public static class PlanPreview
    {
        // Dragging the fill width asks for a rebuild every frame, and a rebuild samples tens of thousands of points.
        private const float RebuildEvery = 0.2f;

        private static readonly GroundRings Rings = new GroundRings();

        private static float _timedUntil;

        // Set by a typed 'rc closingCircle preview on', which lasts the round whatever the saved mode is.
        private static bool _held;

        private static int _builtRevision = -1;
        private static int _builtShape = -1;
        private static int _builtFrom = -1;
        private static int _builtCount = -1;
        private static float _nextBuildAt;

        public static bool IsShowing => Alpha() > 0f;

        public static void Reset()
        {
            Rings.Dispose();
            Invalidate();
            _timedUntil = 0f;
            _held = false;
        }

        // From the panel's time buttons, and from the server answering a typed preview command.
        public static void Show(float seconds)
        {
            if (seconds <= 0f)
            {
                Hide();
                return;
            }

            _held = seconds >= PreviewArgs.HoldSeconds;
            _timedUntil = Time.time + seconds;
            Logger.Log($"Previewing the remaining stages for {seconds:0}s.", LogLevel.INFO);
        }

        public static void Hide()
        {
            _held = false;
            _timedUntil = 0f;
        }

        public static void Draw(float timeRemaining)
        {
            float alpha = Alpha();
            if (alpha <= 0f) return;

            PlanWindow.Visible(ZoneService.Plan, timeRemaining, out int from, out int count);
            if (IsStale(from, count) && (Rings.IsEmpty || Time.unscaledTime >= _nextBuildAt)) Build(from, count);

            Rings.Draw(ClientDisplay.Color, alpha, CasterPreview.Fill);
        }

        // Casters only: a saved Permanent mode from another server must not show a player without the right this one's plan.
        private static float Alpha()
        {
            if (!AdminAccess.MayPreview) return 0f;
            if (_held || CasterPreview.Mode == PreviewMode.Permanent) return 1f;

            return RingFade.TimedAlpha(_timedUntil - Time.time);
        }

        private static bool IsStale(int from, int count) =>
            _builtRevision != ZoneService.Revision || _builtShape != CasterPreview.ShapeVersion ||
            _builtFrom != from || _builtCount != count;

        // Terrain is sampled once per rebuild rather than per frame, because a preview never moves on its own.
        private static void Build(int from, int count)
        {
            Rings.Clear();

            _builtRevision = ZoneService.Revision;
            _builtShape = CasterPreview.ShapeVersion;
            _builtFrom = from;
            _builtCount = count;
            _nextBuildAt = Time.unscaledTime + RebuildEvery;

            var ring = new GroundRing(TerrainSampler.GetTerrainYAt, CasterPreview.FillWidth);
            for (int i = 0; i < count; i++)
            {
                Stage stage = ZoneService.Plan.Stages[from + i];
                Rings.Add(ring.Build(ZoneService.Shape, stage.Center, stage.Radius));
            }
        }

        private static void Invalidate()
        {
            _builtRevision = -1;
            _builtShape = -1;
            _builtFrom = -1;
            _builtCount = -1;
            _nextBuildAt = 0f;
        }
    }
}
