using ClosingCircle.Domain;
using System.Text;
using UnityEngine;

// Nothing outside this class changes zone state.
// Config, rc and the panel are adapters that only call into it.

namespace ClosingCircle
{
    public static class ZoneService
    {
        public const int DefaultDamage = 300;

        public static bool Enabled = true;
        public static bool Announce = true;
        public static ZonePlan Plan = new ZonePlan();
        public static ZoneShape Shape = ZoneShape.Circle;

        public static int Damage = DefaultDamage;
        public static float RepeatSeconds;
        // When set, a client's own look settings are ignored and everyone sees the server's circle.
        // Admins are exempt, since they need to be able to see the zone the way a player reporting a problem does.
        public static bool ForceDisplay { get; set; }

        public static bool Solid;
        public static PushMode PushMode = PushMode.Velocity;
        public static bool Hud = true;


        public static Color Color = new Color(1f, 60f / 255f, 60f / 255f);
        public static float Opacity = 0.24f;
        public static float Height = 40f;
        public static float Fade = 0.6f;

        // 0 is a flat wall.
        // Above that the wall refracts what is behind it, which a client may turn down.
        public static float Blur;

        // The fair line, as a point and a heading in degrees clockwise from north.
        // Written in the config, or read from the map's spawn layout when the map randomizes its spawns (BisectorFromSpawns below).
        public static bool HasBisector;
        public static Vector2 BisectorPoint;
        public static float BisectorHeading;

        // Set by the CustomSpawns argument: the start center and the fair line are taken from the map's spawn layout at every round start, over the numbers above.
        // See SpawnLayout.
        public static bool StartFromSpawns;
        public static bool BisectorFromSpawns;

        // How much of the legal range a randomized center may use. 0 is the same place every round, 1 is all of it.
        public static float Spread = 1f;

        public static Color Tinted => new Color(Color.r, Color.g, Color.b, Opacity);

        // The config's look as one value: what a player without a look of their own sees.
        private const float Percent = 100f;

        public static DisplaySettings Look => DisplayCodec.Clamp(new DisplaySettings
        {
            Color = Color,
            OpacityPercent = Opacity * Percent,
            Height = Height,
            FadePercent = Fade * Percent,
            BlurPercent = Blur * Percent,
            Hud = Hud
        });

        // Bumped whenever something the visual is built from changes, so it can rebuild only when it must.
        public static int LookVersion { get; private set; }
        public static int ShapeVersion { get; private set; }

        // Bumped by any mutation at all.
        // The broadcaster watches this to know when clients are out of date.
        public static int Revision { get; private set; }

        // The longest round clock seen this round, which is the only way a mod learns the round length.
        // Zero until the first tick, so anything reading it has to cope with not knowing yet.
        public static float RoundSeconds { get; private set; }

        // The clock as it stands.
        // Everything driven per frame is handed the value directly; this is for the few things that run outside that flow, like a command deciding what 'now' means.
        public static float TimeRemaining { get; private set; }

        public static void NoteRoundClock(float timeRemaining)
        {
            TimeRemaining = timeRemaining;

            if (timeRemaining > RoundSeconds) RoundSeconds = timeRemaining;
        }

        public static void ResetRoundClock()
        {
            RoundSeconds = 0f;
            TimeRemaining = 0f;
        }

        // Bumped only when the stage list itself changes shape.
        // The resolver watches this rather than the revision, so editing something like opacity never re-rolls a circle that has already been decided.
        public static int PlanVersion { get; private set; }

        // These bump only what the visual watches.
        // The revision is the adapter's job, so one command or one config batch counts as one change rather than two.
        public static void MarkLookChanged() => LookVersion++;

        public static void MarkShapeChanged() => ShapeVersion++;

        // Adapters call this once they have finished mutating, rather than every setter bumping it, so a whole config batch counts as one revision instead of fifteen.
        public static void MarkChanged() => Revision++;

        // A config batch arrives whole and re-arrives on every map change, so the stage list is rebuilt from scratch each time rather than accumulating duplicates.
        public static void ClearStaged()
        {
            Plan.Clear();
            PlanVersion++;
        }

        public static void SetShape(int sides, float rotation)
        {
            Shape = new ZoneShape { Sides = sides, Rotation = rotation };
            MarkShapeChanged();
        }

        public static void AddStage(Stage stage)
        {
            Plan.Add(stage);
            PlanVersion++;
            Logger.Log($"Staged zone step: {stage}", LogLevel.INFO);
        }

        public static bool RemoveStage(int index)
        {
            bool removed = Plan.RemoveAt(index);
            if (removed)
            {
                PlanVersion++;
                MarkChanged();
            }
            return removed;
        }

        public static void ClearStages()
        {
            Plan.Clear();
            PlanVersion++;
            MarkChanged();
        }

        public static ZoneSnapshot Evaluate(float timeRemaining) => PlanEvaluator.Evaluate(Plan, timeRemaining);

        public static bool Contains(ZoneSnapshot zone, Vector2 point) =>
            Shape.Contains(zone.Center, zone.Radius, point);

        public static Vector2 NearestInside(ZoneSnapshot zone, Vector2 point, float inset) =>
            Shape.NearestInside(zone.Center, zone.Radius, point, inset);

        public static string Describe() =>
            $"enabled={Enabled} shape={Shape.Sides}-gon rot={Shape.Rotation:0.#} " +
            $"start={Plan.StartRadius:0.#} at ({Plan.StartCenter.x:0.#}, {Plan.StartCenter.y:0.#})" +
            (StartFromSpawns ? " from spawns " : " ") +
            $"stages={Plan.Count} damage={Damage} solid={Solid} forceDisplay={ForceDisplay} spread={Spread:0.##} " +
            (HasBisector
                ? $"bisector=({BisectorPoint.x:0.#}, {BisectorPoint.y:0.#}) at {BisectorHeading:0.#}deg" +
                  (BisectorFromSpawns ? " from spawns" : string.Empty)
                : BisectorFromSpawns ? "bisector=from spawns, not read yet" : "bisector=none");

        // One line per stage, indexed, because 'stage remove' takes the index this prints.
        public static string DescribeStages()
        {
            if (Plan.Count == 0) return "no stages. The zone will hold at its start size all round.";

            var sb = new StringBuilder();
            for (int i = 0; i < Plan.Count; i++)
            {
                if (i > 0) sb.Append(" | ");
                sb.Append('[').Append(i).Append("] ").Append(Plan.Stages[i]);
            }

            return sb.ToString();
        }
    }
}
