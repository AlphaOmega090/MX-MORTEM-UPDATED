namespace MXMortem
{
    internal static class TickKillProfile
    {
        internal static string PoseFor(string clip)
        {
            if (clip.Contains("grab")) return "reach";
            if (clip.Contains("bite")) return "claw";
            return null;
        }

        internal static float MotionFor(string clip)
        {
            return clip.Contains("bite") ? 1.15f : 0.95f;
        }

        internal static string ContactFor(string clip)
        {
            return clip.Contains("grab") ? "grab" : clip.Contains("bite") ? "bite" : "none";
        }

        internal static float ApproachFor(string clip)
        {
            return clip.Contains("grab") || clip.Contains("bite") ? 0.95f : 0f;
        }
    }
}
