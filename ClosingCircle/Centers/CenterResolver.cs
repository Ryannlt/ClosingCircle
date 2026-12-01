using ClosingCircle.Domain;
using System.Collections.Generic;
using UnityEngine;

// Each stage's center is decided as early as it can be known, so the preview shows where the zone will really go.
// Resolving early never moves the zone, because PlanEvaluator ignores a future stage's center until its FromTime.

namespace ClosingCircle.Centers
{
    public static class CenterResolver
    {
        // A live mode is decided slightly before its stage begins, so the push carrying it reaches clients before the slide starts.
        private const float ResolveLead = 3f;

        private static readonly Dictionary<CenterMode, ICenterSelector> Selectors =
            new Dictionary<CenterMode, ICenterSelector>();

        private static int _seenPlanVersion = -1;

        static CenterResolver()
        {
            // uMod forbids reflection, so the registry is written out by hand.
            Register(new FixedCenter());
            Register(new BisectorCenter());
            Register(new RandomCenter());
            Register(new TeamCenter());
            Register(new PlayersCenter());
        }

        private static void Register(ICenterSelector selector) => Selectors[selector.Mode] = selector;

        public static void Reset()
        {
            ZonePlan plan = ZoneService.Plan;
            for (int i = 0; i < plan.Count; i++) plan.UnresolveStage(i);

            _seenPlanVersion = ZoneService.PlanVersion;
        }

        public static void Step(float timeRemaining)
        {
            ZonePlan plan = ZoneService.Plan;

            bool changed = DropStaleFutures(plan, timeRemaining);

            Vector2 previousCenter = plan.StartCenter;
            float previousRadius = plan.StartRadius;

            // Walked by index rather than tracked with a counter, because adding a stage at runtime re-sorts the list and would leave any counter pointing at the wrong one.
            for (int i = 0; i < plan.Count; i++)
            {
                Stage stage = plan.Stages[i];

                if (!stage.Resolved)
                {
                    bool due = timeRemaining < stage.FromTime + ResolveLead;

                    // Everything after this nests inside its circle, so if this one cannot be known yet nothing beyond it can be either.
                    // Break, never return: returning skipped the publish below, so a stage resolved on the same pass reached no client and they drew a circle the server was not enforcing.
                    if (!due && !CanResolveEarly(stage.Mode)) break;

                    plan.ResolveStage(i, Decide(plan, i, stage, previousCenter, previousRadius));
                    changed = true;

                    Logger.Log($"Resolved stage {i}: {plan.Stages[i]}", LogLevel.INFO);
                }

                previousCenter = plan.Stages[i].Center;
                previousRadius = plan.Stages[i].Radius;
            }

            if (changed) ZoneService.MarkChanged();
        }

        // Adding or removing a stage changes what the ones after it nest inside, so their rolls are void.
        // A stage already closing or finished keeps its center: the zone is flying to it.
        private static bool DropStaleFutures(ZonePlan plan, float timeRemaining)
        {
            if (_seenPlanVersion == ZoneService.PlanVersion) return false;

            _seenPlanVersion = ZoneService.PlanVersion;

            bool changed = false;

            for (int i = 0; i < plan.Count; i++)
            {
                if (!plan.Stages[i].Resolved || timeRemaining < plan.Stages[i].FromTime) continue;

                plan.UnresolveStage(i);
                changed = true;
            }

            return changed;
        }

        private static bool CanResolveEarly(CenterMode mode) =>
            Selectors.TryGetValue(mode, out ICenterSelector selector) && selector.CanResolveEarly;

        private static Vector2 Decide(ZonePlan plan, int index, Stage stage, Vector2 previousCenter,
                                      float previousRadius)
        {
            if (!Selectors.TryGetValue(stage.Mode, out ICenterSelector selector)) selector = Selectors[CenterMode.Fixed];

            var context = new CenterContext
            {
                Index = index,
                PreviousCenter = previousCenter,
                PreviousRadius = previousRadius,
                Radius = stage.Radius,
                Configured = stage.ConfiguredCenter,
                Budget = ZoneService.HasBisector ? FairLine.Budget(plan, index) : FairLine.Unlimited,
                LinePoint = ZoneService.BisectorPoint,
                LineDirection = CenterMath.Direction(ZoneService.BisectorHeading)
            };

            // Nesting is enforced here rather than trusted to each selector, so no mode can produce a zone the players inside the previous one cannot reach.
            Vector2 center = CenterMath.Nest(previousCenter, previousRadius, stage.Radius,
                                             selector.Resolve(context));

            return KeepFairLineInReach(plan, index, stage, previousCenter, previousRadius, center);
        }

        // The same idea one step further: a randomized stage must not wander so far that a later bisector stage can no longer reach the fair line.
        // A written center is an instruction and is left alone, so a Fixed stage that strands a later one is the validator's to report rather than this method's to move.
        private static Vector2 KeepFairLineInReach(ZonePlan plan, int index, Stage stage, Vector2 previousCenter,
                                                   float previousRadius, Vector2 center)
        {
            if (stage.Mode == CenterMode.Fixed || !ZoneService.HasBisector) return center;

            float budget = FairLine.Budget(plan, index);
            if (budget >= FairLine.Unlimited) return center;

            Vector2 direction = CenterMath.Direction(ZoneService.BisectorHeading);
            Vector2 clamped = CenterMath.ClampToLine(center, previousCenter, previousRadius, stage.Radius,
                                                     ZoneService.BisectorPoint, direction, budget);

            if (clamped == center) return center;

            Logger.Log($"Stage {index} held within {budget:0.#}m of the bisector so a later stage can still " +
                       "reach it.", LogLevel.DEBUG);

            return clamped;
        }
    }
}
