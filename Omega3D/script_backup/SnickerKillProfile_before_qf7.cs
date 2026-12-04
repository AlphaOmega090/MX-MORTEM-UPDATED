namespace MXMortem
{
    internal static class SnickerKillProfile
    {
        internal static string PoseFor(string clip)
        {
            if (clip.Contains("roar")) return "scream";
            if (clip.Contains("punch")) return "whip";
            if (clip.Contains("smash")) return "stomp";
            return null;
        }

        internal static float MotionFor(string clip)
        {
            if (clip.Contains("punch")) return 1.25f;
            if (clip.Contains("smash")) return 1.35f;
            return 0.8f;
        }

        internal static string ContactFor(string clip)
        {
            return clip.Contains("punch") || clip.Contains("smash") ? "strike" : "none";
        }

        internal static float ApproachFor(string clip)
        {
            return clip.Contains("punch") || clip.Contains("smash") ? 0.9f : 0f;
        }
    }
}
