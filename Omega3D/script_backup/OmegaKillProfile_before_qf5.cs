namespace MXMortem
{
    // Omega's sequence-specific pose and body-motion tuning.
    internal static class OmegaKillProfile
    {
        internal static string PoseFor(string clip)
        {
            if (clip.Contains("neckgrab")) return "reach";
            if (clip.Contains("laserface")) return "kill_scream";
            if (clip.Contains("drop")) return "crouch";
            if (clip.Contains("leggrab")) return "crawl";
            if (clip.Contains("stomp_leg")) return "stomp";
            if (clip.Contains("catch_punch")) return "whip";
            if (clip.Contains("twist_arm")) return "whip";
            if (clip.Contains("neckbreak")) return "hang";
            return null;
        }

        internal static float MotionFor(string clip)
        {
            if (clip.Contains("laserface")) return 0.55f;
            if (clip.Contains("drop") || clip.Contains("leggrab")) return 1.35f;
            if (clip.Contains("twist_arm")) return 1.2f;
            return 0.95f;
        }

        internal static string ContactFor(string clip)
        {
            if (clip.Contains("neckgrab") || clip.Contains("leggrab") || clip.Contains("twist_arm") || clip.Contains("neckbreak")) return "grab";
            if (clip.Contains("catch_punch") || clip.Contains("stomp_leg")) return "strike";
            return "none";
        }

        internal static float ApproachFor(string clip)
        {
            return clip.Contains("neckgrab") || clip.Contains("leggrab") ? 1.05f :
                clip.Contains("catch_punch") || clip.Contains("twist_arm") ? 0.85f : 0f;
        }
    }
}
