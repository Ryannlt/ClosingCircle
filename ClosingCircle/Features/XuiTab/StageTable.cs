using System;
using System.Collections.Generic;
using System.Globalization;
using ClosingCircle.Domain;
using UnityEngine;

namespace ClosingCircle.Features.XuiTab
{
    public enum StageState
    {
        Done,
        Closing,
        Next,
        Waiting
    }

    // The plan as the Stages page shows it: where each stage stands by the round clock, and times as m:ss of round time left.
    public static class StageTable
    {
        private const int Minute = 60;

        // Before the round clock is known every stage is still to come.
        public static List<StageState> States(IReadOnlyList<Stage> stages, float timeRemaining, bool clockKnown)
        {
            var states = new List<StageState>(stages.Count);
            bool nextFound = false;
            foreach (Stage stage in stages)
            {
                StageState state = !clockKnown || timeRemaining > stage.FromTime ? StageState.Waiting
                    : timeRemaining > stage.ToTime ? StageState.Closing
                    : StageState.Done;
                if (state == StageState.Waiting && !nextFound)
                {
                    state = StageState.Next;
                    nextFound = true;
                }
                states.Add(state);
            }
            return states;
        }

        public static string Clock(float seconds)
        {
            int whole = (int)Math.Round(Math.Max(0f, seconds));
            return $"{whole / Minute}:{(whole % Minute).ToString("00", CultureInfo.InvariantCulture)}";
        }

        // Kept short for the Center column: "20, -15", "Bisector" before it is rolled, "Random 31, 4" after.
        public static string CenterOf(Stage stage)
        {
            string point = $"{Number(stage.Center.x)}, {Number(stage.Center.y)}";
            if (stage.Mode == CenterMode.Fixed) return point;
            return stage.Resolved ? $"{stage.Mode} {point}" : stage.Mode.ToString();
        }

        private static string Number(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
