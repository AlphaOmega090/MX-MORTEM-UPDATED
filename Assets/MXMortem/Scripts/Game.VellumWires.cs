using UnityEngine;

namespace MXMortem
{
    // Vellum grabs you: instead of dying at once you get a Figure-style wiring game. Fix the wires in time and she lets go.
    public partial class Game
    {
        Enemy vwE;
        float vwT, vwCool;
        bool vwKill;

        internal bool VellumCatch(Enemy e)
        {
            if (vwKill) return false;
            if (vwE != null) return true;
            if (vwCool > 0f) return true;
            vwE = e; vwT = 15f;
            e.stun = 9999f;
            ui = "wires"; uiPuzzle = null;
            WiresNew(4);
            Sfx.Play("stinger", 1f);
            Say("VELLUM HAS YOU. Fix the wiring!", 3f);
            return true;
        }

        void VellumWiresTick(float dt)
        {
            if (vwE == null) return;
            if (wwon >= 0f)
            {
                wwon -= dt;
                if (wwon < 0f) VellumRepel();
                return;
            }
            vwT -= dt;
            if (vwT <= 0f)
            {
                var e = vwE; vwE = null; vwKill = true;
                e.stun = 0f; e.grace = 0f;
                CloseUI();
                e.VellumKill();
                vwKill = false;
            }
        }

        void VellumRepel()
        {
            var e = vwE; vwE = null;
            vwCool = 10f;
            CloseUI();
            if (e == null) return;
            e.stun = 0f;
            var pt = MX.Tile(player.transform.position);
            for (int i = 0; i < 40; i++)
            {
                var t = Pathfinder.RandomIn(new RectInt(Mathf.Max(1, pt.x - 40), Mathf.Max(1, pt.y - 40), 80, 80));
                if (Vector2Int.Distance(t, pt) > 24f) { e.transform.position = MX.W(t); break; }
            }
            e.state = "linger"; e.wait = 4f; e.lost = 0f;
            Say("Vellum lets go and slips away.", 3f);
        }

        void VellumCooldownTick(float dt) { if (vwCool > 0f) vwCool -= dt; }
    }
}
