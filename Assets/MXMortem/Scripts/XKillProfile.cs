namespace MXMortem
{
    internal static class XKillProfile
    {
        internal static string PoseFor(string clip)
        {
            if (clip.Contains("charge")) return "lunge";
            if (clip.Contains("grab_neck")) return "reach";
            if (clip.Contains("glitch")) return "whip";
            return null;
        }

        internal static float MotionFor(string clip)
        {
            if (clip.Contains("charge")) return 1.35f;
            if (clip.Contains("glitch")) return 1.2f;
            return 1f;
        }

        internal static string ContactFor(string clip)
        {
            return clip.Contains("grab_neck") ? "grab" : clip.Contains("charge") ? "strike" : "none";
        }

        internal static float ApproachFor(string clip)
        {
            return clip.Contains("charge") || clip.Contains("grab_neck") ? 1f : 0f;
        }
    }
}
