using UnityEngine;

// A mod cannot move the round clock, so advancing shifts the next stage and every one after it by the same delta.
// That keeps the gaps between stages and can never create an overlap.
// Times are seconds remaining, so the delta is positive and everything moves earlier, never past the end.

namespace ClosingCircle.Domain
{
    public static class StageAdvance
    {
        // The first stage that has not begun closing, or -1.
        // The list is sorted by descending FromTime, so the first one the clock has not yet fallen to is the earliest that is still ahead.
        public static int NextIndex(ZonePlan plan, float timeRemaining)
        {
            if (plan == null) return -1;

            for (int i = 0; i < plan.Count; i++)
                if (timeRemaining > plan.Stages[i].FromTime) return i;

            return -1;
        }

        public static bool TryPlan(ZonePlan plan, float timeRemaining, out int index, out float delta)
        {
            delta = 0f;
            index = NextIndex(plan, timeRemaining);
            if (index < 0) return false;

            float start = timeRemaining;

            // Never start before the stage ahead of it has finished closing, or two would be sliding at once and the evaluator would have to pick one.
            // A stage that has already finished has a ToTime the clock has passed, so this leaves the start at the present.
            if (index > 0) start = Mathf.Min(start, plan.Stages[index - 1].ToTime);

            delta = start - plan.Stages[index].FromTime;
            return delta > 0f;
        }

        // True when the stage will not begin at once because the one before it is still closing.
        public static bool WaitsForCurrent(ZonePlan plan, float timeRemaining, int index) =>
            index > 0 && timeRemaining > plan.Stages[index - 1].ToTime;
    }
}
