// MX Mortem - the SECURITY OFFICE in Storage (Part 3's green keycard room) and its desk cameras.
//  * the office is dressed like a night guard's room: desk with monitors, a fan, stacked tapes, a corkboard
//    of employee photos and kids' drawings, a "SECURITY - LIFE CO." plate and one flickering lamp
//  * stand at the desk, press E: the camera screen opens on six fixed feeds (Plaza, Theater, Production,
//    Daycare, MX Express, Generator Hall); A/D or 1-6 flips, E or Esc goes back to the office
//  * the feeds come from the camera rig in Cams.cs (one shared 640x360 RenderTexture, grain, green tint,
//    CAM 0x label and the clock) - this file only adds the desk entry point and the six fixed shots
//  * nothing is paused while you watch: every MX keeps moving, and the office is only as safe as its door
//  * optional: no flag, no step, no item. The office is already unlocked by the story beat that opens it
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    // ---------------------------------------------------------------- the room itself
    public static class SecurityOffice
    {
        static Material wood, steel, dark, screen, paper, cork, glow, tapeMat;

        public static void Build(Level lv)
        {
            if (lv == null) return;
            wood = MX.Mat(new Color(0.34f, 0.24f, 0.15f), 0.35f);
            steel = MX.Mat(new Color(0.42f, 0.45f, 0.47f), 0.55f, 0.35f);
            dark = MX.Mat(new Color(0.09f, 0.09f, 0.11f), 0.4f);
            screen = MX.Mat(new Color(0.45f, 0.85f, 0.55f), 0.2f, 0f, 0.75f);
            paper = MX.Mat(new Color(0.92f, 0.9f, 0.82f), 0.2f);
            cork = MX.Mat(new Color(0.55f, 0.4f, 0.22f), 0.3f);
            glow = MX.Mat(new Color(1f, 0.92f, 0.7f), 0.2f, 0f, 0.9f);
            tapeMat = MX.Mat(new Color(0.07f, 0.07f, 0.08f), 0.5f);

            var root = new GameObject("SecurityOffice").transform;
            root.SetParent(lv.transform, false);

            // the room: x 2..8, y 23..28; the desk stands against the west wall, the guard sits at (4,26)
            var desk = MX.W(new Vector2Int(2, 26));      // against the west wall of the office
            var ceil = lv.Ceil(new Vector2Int(2, 26));

            // ---- desk
            var d = new GameObject("desk").transform; d.SetParent(root, false); d.position = desk;
            d.rotation = Quaternion.Euler(0, 90f, 0);    // monitors and keyboard face the guard's chair (east)
            Box(d, new Vector3(0, 0.86f, 0), new Vector3(1.7f, 0.08f, 0.95f), wood);
            Box(d, new Vector3(-0.78f, 0.43f, 0), new Vector3(0.06f, 0.86f, 0.9f), steel);
            Box(d, new Vector3(0.78f, 0.43f, 0), new Vector3(0.06f, 0.86f, 0.9f), steel);
            Box(d, new Vector3(0, 0.6f, -0.42f), new Vector3(1.6f, 0.44f, 0.05f), dark);
            // three monitors, the middle one bigger, all tilted back a little
            // removed (copyright) Monitor(d, new Vector3(-0.52f, 1.02f, 0.12f), 0.5f, 0.38f, -12f);
            // removed (copyright) Monitor(d, new Vector3(0.0f, 1.06f, 0.06f), 0.68f, 0.46f, -10f);
            // removed (copyright) Monitor(d, new Vector3(0.54f, 1.02f, 0.12f), 0.5f, 0.38f, -14f);
            // a keyboard and a mug ring
            Box(d, new Vector3(0, 0.92f, -0.22f), new Vector3(0.5f, 0.03f, 0.16f), dark);
            MX.Prim(PrimitiveType.Cylinder, d, new Vector3(0.62f, 0.95f, -0.28f), new Vector3(0.07f, 0.05f, 0.07f), paper);

            // ---- the fan: base, cage ring and three blades that keep turning
            var fan = new GameObject("fan").transform; fan.SetParent(root, false);
            fan.position = MX.W(new Vector2Int(5, 27));
            fan.position = new Vector3(fan.position.x, 1.0f, fan.position.z);
            Box(fan, new Vector3(0, -0.12f, 0), new Vector3(0.24f, 0.06f, 0.22f), steel);
            MX.Prim(PrimitiveType.Cylinder, fan, new Vector3(0, -0.02f, 0), new Vector3(0.03f, 0.14f, 0.03f), steel);
            var blades = new GameObject("blades").transform; blades.SetParent(fan, false); blades.localPosition = new Vector3(0, 0.2f, 0);
            Box(blades, Vector3.zero, new Vector3(0.06f, 0.06f, 0.06f), steel);
            for (int i = 0; i < 3; i++)
            {
                var bl = Box(blades, Vector3.zero, new Vector3(0.36f, 0.2f, 0.02f), steel).transform;
                bl.localRotation = Quaternion.Euler(0, 0, i * 120f + 18f);
                bl.localPosition = Quaternion.Euler(0, 0, i * 120f) * new Vector3(0.17f, 0, 0);
            }
            MX.Prim(PrimitiveType.Cylinder, fan, new Vector3(0, 0.2f, -0.03f), new Vector3(0.06f, 0.05f, 0.06f), dark)
                .transform.localRotation = Quaternion.Euler(90f, 0, 0);

            // ---- stacked tapes on the desk corner and on the floor
            var tapes = new GameObject("tapes").transform; tapes.SetParent(root, false);
            tapes.position = desk + new Vector3(0.66f, 0.92f, 0.34f);
            for (int i = 0; i < 5; i++)
                Box(tapes, new Vector3(i * 0.005f, i * 0.045f, i * 0.004f), new Vector3(0.28f, 0.035f, 0.19f), tapeMat);
            var floorTapes = new GameObject("tapes_floor").transform; floorTapes.SetParent(root, false);
            floorTapes.position = MX.W(new Vector2Int(3, 25)) + new Vector3(0, 0.06f, 0);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 2; j++)
                    Box(floorTapes, new Vector3(i * 0.32f, j * 0.05f, 0), new Vector3(0.28f, 0.035f, 0.19f), tapeMat);

            // ---- corkboard above the desk: employee photos and the kids' drawings of the MXs
            var wallX = MX.W(new Vector2Int(1, 26)).x + MX.S * 0.5f + 0.02f;   // the west wall face
            var board = new GameObject("corkboard").transform; board.SetParent(root, false);
            board.position = new Vector3(wallX, 2.05f, desk.z + 1.25f);
            board.rotation = Quaternion.Euler(0, 90f, 0);                        // local +Z faces into the room
            Box(board, Vector3.zero, new Vector3(1.5f, 1.0f, 0.04f), cork);
            Box(board, new Vector3(0, 0, 0.021f), new Vector3(1.4f, 0.9f, 0.005f), new Color(0.62f, 0.47f, 0.28f), 0);
            // photos: pale little portraits with a dark head-and-shoulders
            for (int i = 0; i < 8; i++)
            {
                float px = -0.58f + (i % 4) * 0.38f, py = 0.28f - (i / 4) * 0.4f;
                Box(board, new Vector3(px, py, 0.028f), new Vector3(0.24f, 0.28f, 0.004f), paper);
                Box(board, new Vector3(px, py - 0.03f, 0.031f), new Vector3(0.12f, 0.13f, 0.003f), new Color(0.32f, 0.24f, 0.2f), 0);
                Box(board, new Vector3(px, py + 0.07f, 0.031f), new Vector3(0.08f, 0.08f, 0.003f), new Color(0.85f, 0.7f, 0.55f), 0);
            }
            // drawings: bright crayon scribbles pinned along the bottom
            var crayon = new[] { new Color(0.9f, 0.25f, 0.2f), new Color(0.2f, 0.45f, 0.85f), new Color(0.95f, 0.75f, 0.15f), new Color(0.25f, 0.65f, 0.3f) };
            for (int i = 0; i < 4; i++)
            {
                float px = -0.52f + i * 0.34f;
                Box(board, new Vector3(px, -0.36f, 0.028f), new Vector3(0.24f, 0.22f, 0.004f), paper);
                Box(board, new Vector3(px - 0.02f, -0.34f, 0.031f), new Vector3(0.13f, 0.11f, 0.003f), crayon[i], 0);
                Box(board, new Vector3(px + 0.06f, -0.4f, 0.031f), new Vector3(0.06f, 0.03f, 0.003f), crayon[(i + 1) % 4], 0);
            }

            // ---- room plate over the board
            var plate = new GameObject("plate").transform; plate.SetParent(root, false);
            plate.position = new Vector3(wallX, 2.86f, desk.z + 0.55f);
            plate.rotation = Quaternion.Euler(0, 90f, 0);
            Box(plate, Vector3.zero, new Vector3(1.35f, 0.3f, 0.04f), dark);
            Box(plate, new Vector3(0, 0, 0.024f), new Vector3(1.26f, 0.22f, 0.004f), new Color(0.1f, 0.28f, 0.16f), 0);
            var lbl = MX.Text(plate, new Vector3(0, 0, 0.03f), "SECURITY  -  LIFE CO.", new Color(0.92f, 0.95f, 0.85f), 0.03f, 96).transform;
            lbl.localRotation = Quaternion.Euler(0, 180f, 0);   // text reads into the room

            // ---- one flickering lamp over the desk
            var lampGo = new GameObject("office_lamp"); lampGo.transform.SetParent(root, false);
            lampGo.transform.position = new Vector3(desk.x + 0.4f, ceil - 0.55f, desk.z);
            Box(lampGo.transform, new Vector3(0, 0.16f, 0), new Vector3(0.5f, 0.08f, 0.5f), steel);
            Box(lampGo.transform, new Vector3(0, 0.06f, 0), new Vector3(0.42f, 0.06f, 0.42f), glow);
            var light = new GameObject("office_light").AddComponent<Light>();
            light.transform.SetParent(lampGo.transform, false);
            light.transform.localPosition = new Vector3(0, -0.1f, 0);
            light.type = LightType.Point;
            light.range = 7.5f;
            light.intensity = 1.5f;
            light.color = new Color(1f, 0.9f, 0.72f);
            light.shadows = LightShadows.Soft;

            // ---- a sign by the door, so the room reads from the corridor
            var doorBoard = new GameObject("door_plate").transform; doorBoard.SetParent(root, false);
            var doorTile = MX.W(new Vector2Int(7, 26));
            doorBoard.position = new Vector3(doorTile.x - 0.9f, 2.3f, doorTile.z + 0.2f);
            doorBoard.rotation = Quaternion.Euler(0, 180f, 0);
            Box(doorBoard, Vector3.zero, new Vector3(0.95f, 0.34f, 0.04f), dark);
            Box(doorBoard, new Vector3(0, 0, 0.024f), new Vector3(0.86f, 0.26f, 0.004f), new Color(0.72f, 0.12f, 0.1f), 0);
            var dl = MX.Text(doorBoard, new Vector3(0, 0, 0.03f), "AUTHORISED STAFF ONLY", new Color(1f, 0.92f, 0.8f), 0.024f, 96).transform;
            dl.localRotation = Quaternion.Euler(0, 180f, 0);

            // ---- the fan spins and the lamp flickers (one tiny behaviour, no colliders, nothing blocking)
            var fx = root.gameObject.AddComponent<SecOfficeFx>();
            fx.fan = blades;
            fx.lamp = light;
            fx.baseIntensity = light.intensity;
        }

        static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m, int _ = 0)
        {
            var g = MX.Prim(PrimitiveType.Cube, p, pos, size, m);
            g.isStatic = true;
            return g;
        }

        static GameObject Box(Transform p, Vector3 pos, Vector3 size, Color c, int _ = 0)
        {
            return Box(p, pos, size, MX.Mat(c, 0.3f));
        }

        static void Monitor(Transform desk, Vector3 pos, float w, float h, float tilt)
        {
            var m = new GameObject("monitor").transform;
            m.SetParent(desk, false);
            m.localPosition = pos;
            m.localRotation = Quaternion.Euler(tilt, 0, 0);
            Box(m, Vector3.zero, new Vector3(w, h, 0.05f), dark);
            Box(m, new Vector3(0, 0, 0.03f), new Vector3(w - 0.07f, h - 0.07f, 0.01f), screen);
            Box(m, new Vector3(0, -h * 0.5f - 0.05f, -0.02f), new Vector3(0.07f, 0.1f, 0.07f), steel);
        }
    }

    // spin the fan, flicker the lamp: cheap, always on, no allocations
    public class SecOfficeFx : MonoBehaviour
    {
        public Transform fan;
        public Light lamp;
        public float baseIntensity = 1.5f;
        float t, off;

        void Update()
        {
            if (fan != null) fan.Rotate(0f, 0f, 900f * Time.deltaTime, Space.Self);
            if (lamp == null) return;
            t += Time.deltaTime;
            off -= Time.deltaTime;
            if (off <= 0f)
            {
                // mostly steady, with a stutter every few seconds and the odd longer dropout
                off = Random.Range(0.06f, 0.5f);
                float f = Random.value;
                lamp.intensity = f < 0.12f ? 0.05f : (f < 0.35f ? baseIntensity * Random.Range(0.35f, 0.7f) : baseIntensity);
            }
            lamp.intensity = Mathf.Lerp(lamp.intensity, baseIntensity, Time.deltaTime * 0.4f) * 0.995f + lamp.intensity * 0.005f;
        }
    }

    // ---------------------------------------------------------------- the desk and its six feeds
    public partial class Game
    {
        // the six fixed cameras: the night guard's rounds
        static readonly string[] SEC_IDS = { "plaza", "theater", "production", "daycare", "express", "genhall" };
        static readonly string[] SEC_LABEL = { "THE PLAZA", "THEATER", "PRODUCTION", "DAYCARE", "MX EXPRESS", "GENERATOR HALL" };
        static readonly Vector2Int SEC_DESK = new Vector2Int(3, 26);

        List<SecCam> secSaved;      // the normal camera list, put back when the desk closes
        bool secDeskOpen;
        public bool SecDeskOn { get { return secDeskOpen; } }

        // is the player standing at the desk in the Storage security office?
        public bool NearSecDesk()
        {
            if (player == null || level == null) return false;
            var t = MX.Tile(player.transform.position);
            if (!MX.InRect(MX.Area("storage"), t)) return false;
            return Mathf.Abs(t.x - SEC_DESK.x) + Mathf.Abs(t.y - SEC_DESK.y) <= 1;
        }

        // called from TickPlay before the camera hold check; returns true when it handled E this frame
        bool SecDeskTick()
        {
            if (state != "play") return false;
            bool near = NearSecDesk();
            if (secDeskOpen)
            {
                if (Inp.Down(K.E) || Inp.Down(K.Esc)) { CloseDeskCams(); return true; }
                if (!near || player.hidden) CloseDeskCams();
                return false;
            }
            if (near && ui == "" && Inp.Down(K.E)) { OpenDeskCams(); return true; }
            return false;
        }

        void OpenDeskCams()
        {
            if (secCams.Count == 0) BuildSecCams();
            var six = new List<SecCam>();
            for (int i = 0; i < SEC_IDS.Length; i++)
            {
                var c = FixedCam(SEC_IDS[i], SEC_LABEL[i]);
                if (c != null) six.Add(c);
            }
            if (six.Count == 0) return;
            if (secSaved == null) secSaved = new List<SecCam>(secCams);
            secCams.Clear();
            secCams.AddRange(six);
            camIdx = 0;
            camsForce = true;          // keeps the feed open without holding TAB
            ui = "cams";
            secDeskOpen = true;
            camStatic = 0.35f;
            Sfx.Play("buzz", 0.15f, 2f);
            Say("Six feeds. Nothing on this screen is paused - watch the door.", 3f);
        }

        void CloseDeskCams()
        {
            if (!secDeskOpen) return;
            secDeskOpen = false;
            camsForce = false;
            if (ui == "cams") ui = "";
            if (secSaved != null) { secCams.Clear(); secCams.AddRange(secSaved); secSaved = null; }
            camIdx = 0;
        }

        // a fixed shot from the corner of a room, facing its middle
        SecCam FixedCam(string id, string label)
        {
            var a = MX.Area(id);
            if (a.width <= 1 || a.height <= 1) return null;
            float h = 4.2f;
            var pos = MX.W(new Vector2(a.x + 1.2f, a.y + 1.2f), h);
            var look = MX.W(new Vector2(a.x + a.width * 0.5f, a.y + a.height * 0.5f), 0.9f);
            return new SecCam { id = id, name = label, pos = pos, look = look, tile = new Vector2Int(a.x + 1, a.y + 1) };
        }
    }
}
