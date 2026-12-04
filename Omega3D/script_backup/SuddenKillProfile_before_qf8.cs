namespace MXMortem
{
    internal static class SuddenKillProfile
    {
        internal static string PoseFor(string clip)
        {
            if (clip.Contains("lift")) return "raised";
            if (clip.Contains("squeeze")) return "grab";
            if (clip.Contains("throw")) return "lunge";
            if (clip.Contains("stomp")) return "stomp";
            return null;
        }

        internal static float MotionFor(string clip)
        {
            if (clip.Contains("throw") || clip.Contains("stomp")) return 1.3f;
            return 0.9f;
        }

        internal static string ContactFor(string clip)
        {
            return clip.Contains("lift") || clip.Contains("squeeze") ? "grab" :
                clip.Contains("throw") || clip.Contains("stomp") ? "strike" : "none";
        }

        internal static float ApproachFor(string clip)
        {
            return clip.Contains("lift") || clip.Contains("squeeze") || clip.Contains("throw") ? 1f :
                clip.Contains("stomp") ? 0.75f : 0f;
        }
    }
}
