// MX Mortem - autopilot for the ending (development tool, used by the automated play-through):
// walks the escape route and does each action the way a player would.
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        public bool endAuto;
        Vector3 autoPos; bool autoPosSet;

        void EndAutopilot(float dt)
        {
            Vector3 pl = ELocal(player.transform.position);
            float ps = Project(pl);
            Vector3? goal = null;
            Inp.autoE = false; Inp.autoClick = false; Inp.autoCtrl = false;
            switch (ePhase)
            {
                case "intro":
                    goal = new Vector3(0, 0, 10.5f); Inp.autoE = MX.Flat(pl, new Vector3(0, 0, 12f)) < 3f; break;
                case "tube": case "burst": case "roar": break;
                case "charge": case "brawl":
                    goal = PathAt(ps + 3f); break;
                case "chase":
                    if (pl.z < 84f) goal = PathAt(ps + 3f);
                    else if (!eDoorShut) { goal = new Vector3(10f, 0, 87.6f); Inp.autoE = MX.Flat(pl, new Vector3(10, 0, 86.5f)) < 3f; }
                    else if (!eRideOn) { goal = new Vector3(15.6f, 0, 91.3f); Inp.autoE = MX.Flat(pl, new Vector3(16, 0, 92)) < 2f; }
                    else { goal = ELocal(eCart.position) + new Vector3(0, 0, -1.2f); Inp.autoE = MX.Flat(pl, ELocal(eCart.position)) < 2.4f; }
                    break;
                case "ride":
                    foreach (var b in eBeams) { float a = b - eRideS; if (a > -0.5f && a < 4f) Inp.autoCtrl = true; }
                    break;
                case "seek":
                    if (pl.z < 256f) goal = PathAt(ps + 3f);
                    else { goal = new Vector3(27.4f, 0, 275f); Inp.autoE = MX.Flat(pl, new Vector3(27.6f, 0, 275f)) < 3f; }
                    break;
                case "buried":
                    if (phaseT > 2f) goal = ELocal(eCage.position);
                    break;
                case "grab": case "qte": Inp.autoClick = true; break;
            }
            if (!goal.HasValue || MX.Flat(autoPos, player.transform.position) > 1.5f) autoPosSet = false;
            if (goal.HasValue)
            {
                Vector3 d = goal.Value - pl; d.y = 0;
                float spd = 6f;   // a sprinting player
                if (d.magnitude > 0.15f)
                {
                    Vector3 step = d.normalized * Mathf.Min(d.magnitude, spd * dt);
                    autoPos = (autoPosSet ? autoPos : player.transform.position) + step;   // move from where the autopilot left you, not where physics nudged you
                    autoPos.y = player.transform.position.y;
                    autoPosSet = true;
                    player.Teleport(autoPos);
                    player.Face(d.normalized);
                }
            }
        }
    }
}
