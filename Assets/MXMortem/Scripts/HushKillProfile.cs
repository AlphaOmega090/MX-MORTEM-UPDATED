namespace MXMortem
{
    internal static class HushKillProfile
    {
        internal static string PoseFor(string clip)
        {
            if (clip.Contains("grab")) return "reach";
            if (clip.Contains("punt")) return "stomp";
            if (clip.Contains("watch")) return "point";
            return null;
        }

        internal static float MotionFor(string clip)
        {
            if (clip.Contains("punt")) return 1.25f;
            if (clip.Contains("watch")) return 0.45f;
            return 0.9f;
        }

        internal static string ContactFor(string clip)
        {
            return clip.Contains("grab") ? "grab" : clip.Contains("punt") ? "strike" : "none";
        }

        internal static float ApproachFor(string clip)
        {
            return clip.Contains("grab") || clip.Contains("punt") ? 1.05f : 0f;
        }
    }
}
