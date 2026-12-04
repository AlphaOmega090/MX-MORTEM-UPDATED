namespace MXMortem
{
    internal static class AagarKillProfile
    {
        internal static string PoseFor(string clip)
        {
            if (clip.Contains("leap")) return "reach";
            if (clip.Contains("pin")) return "reach";
            if (clip.Contains("bite")) return "claw";
            return null;
        }

        internal static float MotionFor(string clip)
        {
            if (clip.Contains("leap")) return 1.3f;
            return clip.Contains("bite") ? 1.15f : 0.9f;
        }

        internal static string ContactFor(string clip)
        {
            return clip.Contains("pin") ? "grab" : clip.Contains("bite") ? "bite" : clip.Contains("leap") ? "strike" : "none";
        }

        internal static float ApproachFor(string clip)
        {
            return clip.Contains("leap") || clip.Contains("pin") || clip.Contains("bite") ? 0.95f : 0f;
        }
    }
}
