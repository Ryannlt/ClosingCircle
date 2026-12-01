using UnityEngine;

namespace ClosingCircle.Domain
{
    public static class RingFade
    {
        // Ryan's call: every ground ring fades in and out over five seconds, with no setting for it.
        public const float FadeSeconds = 5f;

        // Inside the set time rather than after it, so a 60 second preview is gone at 60 seconds.
        public static float TimedAlpha(float secondsLeft) => Mathf.Clamp01(secondsLeft / FadeSeconds);

        public static float FadeInAlpha(float elapsed) => Mathf.Clamp01(elapsed / FadeSeconds);
    }
}
