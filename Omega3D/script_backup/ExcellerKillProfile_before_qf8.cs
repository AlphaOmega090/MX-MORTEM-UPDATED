namespace MXMortem
{
    internal static class ExcellerKillProfile
    {
        internal static string PoseFor(string clip)
        {
            if (clip.Contains("impale")) return "point";
            if (clip.Contains("bite")) return "claw";
            return null;
        }

        internal static float MotionFor(string clip)
        {
            return clip.Contains("impale") ? 0.9f : 0.8f;
        }

        internal static string ContactFor(string clip)
        {
            return clip.Contains("impale") ? "strike" : clip.Contains("bite") ? "bite" : "none";
        }

        internal static float ApproachFor(string clip)
        {
            return clip.Contains("impale") || clip.Contains("bite") ? 0.95f : 0f;
        }
    }
}
