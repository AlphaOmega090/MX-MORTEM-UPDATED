using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        static readonly int[] VELLUM_SEQUENCE = { 0, 1, 2 };
        static readonly string[] VELLUM_GESTURES = { "BOW", "WAVE", "CROSS ARMS" };
        static readonly string[] VELLUM_KEYS = { "UP", "RIGHT", "DOWN" };
        static readonly Vector2[] VELLUM_WHEEL_OFFSETS = { new Vector2(0f, -62f), new Vector2(128f, 42f), new Vector2(-128f, 42f) };

        Enemy rehearsalVellum;
        string rehearsalPhase = "";
        int rehearsalStep, rehearsalMistakes, rehearsalLastGesture = -1;
        float rehearsalPause, rehearsalWindow, rehearsalAdvance;
        bool rehearsalResetAfterPause;

        void ResetVellumEncounter()
        {
            rehearsalVellum = null;
            rehearsalPhase = "";
            rehearsalStep = rehearsalMistakes = 0;
            rehearsalLastGesture = -1;
            rehearsalPause = rehearsalWindow = rehearsalAdvance = 0f;
            rehearsalResetAfterPause = false;
        }

        internal bool TickVellum(Enemy enemy, float dt)
        {
            if (enemy == null || enemy.kind != "vellum") return false;
            if (rehearsalVellum == null)
            {
                if (enemy.Dist() > 8f || player.hidden || !enemy.LOS(player.HeadPos())) return false;
                rehearsalVellum = enemy;
                rehearsalStep = rehearsalMistakes = 0;
                rehearsalLastGesture = -1;
                rehearsalPhase = Flag("vellum_rehearsal_learned") ? "wait" : "clue";
                rehearsalPause = rehearsalPhase == "wait" ? 1.2f : 0f;
                rehearsalWindow = 8f;
                MXVoice.Sal("vellum_02", 1f, true);
                if (rehearsalPhase == "wait") Say("Vellum is waiting. Repeat the three reception gestures.", 3f);
                else Say("Vellum is waiting for the sequence at Reception.", 3f);
                if (enemy.rig != null) enemy.rig.Express("stare");
            }
            if (rehearsalVellum != enemy) return false;

            float dist = enemy.Dist();
            if (dist > 18f && rehearsalPhase != "attack")
            {
                if (ui == "vellum") CloseUI();
                ResetVellumEncounter();
                return false;
            }

            if (rehearsalPhase == "clue")
            {
                enemy.state = "linger";
                FaceVellum(enemy, dt);
                if (Flag("vellum_rehearsal_learned"))
                {
                    rehearsalPhase = "wait";
                    rehearsalPause = 1.2f;
                    rehearsalWindow = 8f;
                    Say("She begins The Rehearsal.", 2f);
                }
                return true;
            }

            if (rehearsalPhase == "advance")
            {
                rehearsalAdvance -= dt;
                if (rehearsalAdvance <= 0f)
                {
                    rehearsalPhase = "wait";
                    rehearsalPause = 0.65f;
                    rehearsalWindow = 7.5f;
                    enemy.state = "linger";
                    if (enemy.rig != null) enemy.rig.Express("stare");
                    Say("Vellum waits for your next gesture.", 2f);
                    FaceVellum(enemy, dt);
                    return true;
                }
                return false;
            }

            if (rehearsalPhase != "wait") return false;

            enemy.state = "linger";
            FaceVellum(enemy, dt);
            if (rehearsalPause > 0f)
            {
                rehearsalPause -= dt;
                if (rehearsalPause <= 0f && rehearsalResetAfterPause)
                {
                    rehearsalResetAfterPause = false;
                    rehearsalWindow = 8f;
                }
                return true;
            }

            rehearsalWindow -= dt;
            if (rehearsalWindow <= 0f)
                VellumMistake(enemy, rehearsalLastGesture < 0 ? 1 : rehearsalLastGesture, true);
            return rehearsalPhase == "wait";
        }

        void FaceVellum(Enemy enemy, float dt)
        {
            Vector3 look = player.transform.position - enemy.transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                enemy.transform.rotation = Quaternion.Slerp(enemy.transform.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-dt * 5f));
        }

        internal bool VellumMayGrab(Enemy enemy)
        {
            return enemy != rehearsalVellum || rehearsalPhase == "attack";
        }

        void TryOpenVellumWheel()
        {
            if (rehearsalVellum == null || rehearsalPhase != "wait" || player.hidden || rehearsalVellum.Dist() > 10f) return;
            OpenUI("vellum");
        }

        void VellumSubmitGesture(int gesture)
        {
            if (ui != "vellum" || rehearsalVellum == null || rehearsalPhase != "wait") return;
            player.PlayEmote(gesture);
            rehearsalLastGesture = gesture;
            if (gesture == VELLUM_SEQUENCE[rehearsalStep])
            {
                rehearsalStep++;
                rehearsalPause = 1.25f;
                rehearsalWindow = 8f;
                if (rehearsalVellum.rig != null) rehearsalVellum.rig.Express(VellumPose(gesture));
                Sfx.Play("chime", 0.6f);
                if (rehearsalStep == VELLUM_SEQUENCE.Length)
                {
                    rehearsalStep = 0;
                    rehearsalMistakes = 0;
                    rehearsalPause = 6f;
                    rehearsalWindow = 0f;
                    rehearsalResetAfterPause = true;
                    CloseUI();
                    Say("Sequence complete. Vellum freezes in place.", 3f);
                    MXVoice.Sal("vellum_09", 1f, true);
                }
                else { Say("Correct. Vellum pauses.", 1.5f); MXVoice.Sal(rehearsalStep == 1 ? "vellum_04" : "vellum_05", 1f, true); }
                return;
            }

            VellumMistake(rehearsalVellum, gesture, false);
        }

        void VellumMistake(Enemy enemy, int gesture, bool timedOut)
        {
            rehearsalMistakes++;
            rehearsalStep = 0;
            rehearsalLastGesture = gesture;
            rehearsalAdvance = 1.5f;
            if (enemy.rig != null) enemy.rig.Express(VellumPose(gesture));
            if (ui == "vellum") CloseUI();
            Sfx.Play("buzz", 0.8f);
            MXVoice.Sal(rehearsalMistakes >= 3 ? "vellum_10" : (rehearsalMistakes == 1 ? "vellum_07" : "vellum_08"), 1f, true);

            if (rehearsalMistakes >= 3)
            {
                rehearsalPhase = "attack";
                enemy.state = "chase";
                enemy.target = player.transform.position;
                enemy.lost = 4f;
                if (enemy.rig != null) enemy.rig.Express("lunge");
                Say("Vellum's imitation breaks. She lunges!", 2.5f);
                return;
            }

            rehearsalPhase = "advance";
            enemy.state = "chase";
            enemy.target = player.transform.position;
            enemy.lost = 4f;
            Say(timedOut ? "Too slow. Vellum copies your last pose and advances." : "Wrong gesture. Vellum copies you and advances.", 2.5f);
        }

        static string VellumPose(int gesture)
        {
            switch (gesture)
            {
                case 0: return "vellum_bow";
                case 1: return "vellum_wave";
                default: return "vellum_cross";
            }
        }

        void DrawVellumWheel(float w, float h)
        {
            float cx = w * 0.5f, cy = h * 0.5f;
            Box(new Rect(0, 0, w, h), new Color(0.01f, 0.01f, 0.025f, 0.58f));
            Box(new Rect(cx - 280, cy - 205, 560, 410), new Color(0.04f, 0.025f, 0.09f, 0.96f));
            Box(new Rect(cx - 280, cy - 205, 5, 410), new Color(0.86f, 0.08f, 0.14f));
            Lbl(new Rect(cx - 250, cy - 188, 500, 35), "THE REHEARSAL", sMid, new Color(1f, 0.82f, 0.7f));
            Lbl(new Rect(cx - 245, cy - 150, 490, 28), "Repeat the gesture sequence. Choose with the arrow keys.", sSmall, new Color(0.78f, 0.84f, 0.92f));

            int expected = VELLUM_SEQUENCE[rehearsalStep];
            for (int i = 0; i < VELLUM_GESTURES.Length; i++)
            {
                Vector2 offset = VELLUM_WHEEL_OFFSETS[i];
                var rect = new Rect(cx + offset.x - 78f, cy + offset.y - 31f, 156f, 62f);
                bool active = i == expected;
                Box(rect, active ? new Color(0.55f, 0.23f, 0.09f, 0.98f) : new Color(0.14f, 0.1f, 0.2f, 0.96f));
                Lbl(new Rect(rect.x, rect.y + 3f, rect.width, 22f), VELLUM_KEYS[i], sSmall, active ? new Color(1f, 0.86f, 0.46f) : new Color(0.58f, 0.65f, 0.76f));
                Lbl(new Rect(rect.x, rect.y + 27f, rect.width, 26f), VELLUM_GESTURES[i], sSmall, Color.white);
            }

            Lbl(new Rect(cx - 230, cy + 112f, 460f, 30f), "GESTURE " + (rehearsalStep + 1) + " / " + VELLUM_SEQUENCE.Length, sSmall, new Color(0.7f, 0.9f, 1f));
            Box(new Rect(cx - 180, cy + 151f, 360f, 8f), new Color(0.16f, 0.16f, 0.2f));
            Box(new Rect(cx - 180, cy + 151f, 360f * Mathf.Clamp01(rehearsalWindow / 8f), 8f), new Color(0.15f, 0.82f, 0.95f));
            Lbl(new Rect(cx - 230, cy + 165f, 460f, 26f), "R or ESC to close", sSmall, new Color(0.72f, 0.72f, 0.76f));
        }
    }
}
