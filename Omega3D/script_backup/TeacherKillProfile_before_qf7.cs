namespace MXMortem
{
    internal static class TeacherKillProfile
    {
        internal static string PoseFor(string clip)
        {
            if (clip.Contains("pushdown")) return "reach";
            if (clip.Contains("stab")) return "point";
            if (clip.Contains("glare")) return "stare";
            return null;
        }

        internal static float MotionFor(string clip)
        {
            if (clip.Contains("pushdown")) return 1.1f;
            if (clip.Contains("stab")) return 0.8f;
            if (clip.Contains("glare")) return 0.5f;
            return 0.9f;
        }

        internal static string ContactFor(string clip)
        {
            if (clip.Contains("pushdown")) return "grab";
            if (clip.Contains("stab")) return "strike";
            return "none";
        }

        internal static float ApproachFor(string clip)
        {
            return clip.Contains("stab") ? 1.05f : clip.Contains("pushdown") ? 0.9f : 0f;
        }
    }
}
