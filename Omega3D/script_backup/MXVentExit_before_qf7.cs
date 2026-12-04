// SESSION QF2 - Omega's way out of a vent. One shared sequence, so the ending and the tour play the
// very same thing: he hauls himself out (CS_ClimbUp), finds his feet (CS_StandUp), roars (CS_Roar) and
// then runs upright. He never drops into the crawl the old procedural rigs used for the tunnels.
using UnityEngine;

namespace MXMortem
{
    public class MXVentExit
    {
        public const float CLIMB = 1.25f;   // seconds of CS_ClimbUp
        public const float STAND = 0.85f;   // seconds of CS_StandUp
        public const float ROAR = 1.35f;    // seconds of CS_Roar
        public static readonly string[] Clips = { "CS_ClimbUp", "CS_StandUp", "CS_Roar" };

        public static float Total { get { return CLIMB + STAND + ROAR; } }

        public MXM2Body bod;
        public string kind = "omega";
        public int stage = -1;      // 0 climb, 1 stand, 2 roar, 3 finished
        public float t;

        public void Begin()
        {
            t = 0f; stage = -1;
            if (bod == null) bod = MXCutAnim.BodyOf(kind);
        }

        // Advance one frame; returns the stage. The body is left on CS_Roar when it finishes, so the
        // caller decides how to blend into the run.
        public int Tick(float dt)
        {
            if (bod == null) bod = MXCutAnim.BodyOf(kind);
            t += dt;
            int want = t < CLIMB ? 0 : t < CLIMB + STAND ? 1 : t < Total ? 2 : 3;
            if (want != stage)
            {
                stage = want;
                if (bod != null && want < 3)
                {
                    MXCutAnim.Play(bod, Clips[want], want == 0 ? 0.12f : 0.18f);
                    bod.anim.speed = 1f;
                }
                Debug.Log("VENTEXIT " + kind + " stage=" + want +
                          (want < 3 ? " clip=" + Clips[want] : " done") + " t=" + t.ToString("0.00"));
            }
            return stage;
        }

        // After the roar: upright run, legs turning at the speed he is actually travelling so the feet
        // never skate (the stride table is the metres per second each clip covers at 1x).
        public void ToRun(float metresPerSecond)
        {
            if (bod == null) return;
            if (bod.clip != "Run") MXCutAnim.State(bod, "Run", 0.2f);
            bod.anim.speed = Mathf.Clamp(metresPerSecond / 4.73f, 0.4f, 2.4f);
        }
    }
}
