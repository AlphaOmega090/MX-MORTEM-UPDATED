// MX Mortem - each MX's movement personality (the "mascot profile" idea, kept in code so the game builds itself):
// how heavy it feels, how fast it turns, how lazily its head follows you, how much it sways when idle,
// and how long it winds up before it grabs you.
using UnityEngine;

namespace MXMortem
{
    public struct MXProfile
    {
        public float accelTime;   // seconds to reach full speed (higher = heavier)
        public float turnRate;    // degrees per second when chasing (patrol turns at 60%)
        public float headSmooth;  // seconds for the head to catch up with you (lower = snappier)
        public float sway;        // idle sway in degrees
        public float breath;      // breathing in degrees
        public float windup;      // seconds of anticipation before a grab

        public static MXProfile For(string kind)
        {
            switch (kind)
            {
                // tall stalker, Huggy-style: heavy momentum, slow lazy head, long wind-up
                case "omega": return new MXProfile { accelTime = 0.6f, turnRate = 300f, headSmooth = 0.35f, sway = 1.2f, breath = 1.4f, windup = 0.5f };
                case "teacher":
                case "x":
                case "snicker": return new MXProfile { accelTime = 0.45f, turnRate = 340f, headSmooth = 0.3f, sway = 1.0f, breath = 1.2f, windup = 0.4f };
                // big and heavy: slow to start, slow to turn
                case "kabob":
                case "exceller": return new MXProfile { accelTime = 0.8f, turnRate = 220f, headSmooth = 0.4f, sway = 0.6f, breath = 1.8f, windup = 0.55f };
                // the beagle: quick and eager
                case "aagar": return new MXProfile { accelTime = 0.3f, turnRate = 480f, headSmooth = 0.2f, sway = 1.5f, breath = 1.0f, windup = 0.35f };
                // creepy-smooth: drifts, sways, very slow head turns
                case "hush": return new MXProfile { accelTime = 0.35f, turnRate = 360f, headSmooth = 0.5f, sway = 2.0f, breath = 0.6f, windup = 0.3f };
                // light and skittery
                case "tick": return new MXProfile { accelTime = 0.15f, turnRate = 620f, headSmooth = 0.12f, sway = 2.5f, breath = 0.8f, windup = 0.25f };
                case "echo": return new MXProfile { accelTime = 0.3f, turnRate = 420f, headSmooth = 0.25f, sway = 1.5f, breath = 1.0f, windup = 0.35f };
                case "pup": return new MXProfile { accelTime = 0.15f, turnRate = 600f, headSmooth = 0.15f, sway = 0f, breath = 0f, windup = 0.25f };
                default: return new MXProfile { accelTime = 0.4f, turnRate = 380f, headSmooth = 0.3f, sway = 1.0f, breath = 1.0f, windup = 0.35f };
            }
        }
    }
}
