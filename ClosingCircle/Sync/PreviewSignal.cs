using System.Globalization;

// Travels on its own mod message, so it carries no state and can never be mistaken for the plan.

namespace ClosingCircle.Sync
{
    public static class PreviewSignal
    {
        public static string Encode(float seconds) =>
            seconds.ToString("0.##", CultureInfo.InvariantCulture);

        public static bool TryDecode(string message, out float seconds)
        {
            seconds = 0f;

            if (string.IsNullOrEmpty(message)) return false;

            return float.TryParse(message, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
        }
    }
}
