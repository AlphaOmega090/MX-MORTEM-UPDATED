// MX Mortem - the game: hours (chapters), flags, items, puzzles, doors, events, chases, the Security Office, checkpoints
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MXMortem
{
    public class Item
    {
        public string type;
        public string key;   // stable run-wide identity; UIDs are regenerated when a chapter rebuilds
        public int id, uid;
        public bool taken, spawned, raised;
        public GameObject go, ring;
        public Vector3 pos;
    }

    // A spawned item has to keep its identity across checkpoint rebuilds, so the checkpoint stores
    // the key as well as the type/position.
    [System.Serializable]
    class SavedItem
    {
        public string type;
        public string key;
        public int id;
        public Vector3 pos;
    }

    public class Lure
    {
        public Vector3 pos, from;
        public float t, r, fly;
        public string kind;
        public GameObject go;
    }

    public class PDoor
    {
        public Dictionary<string, object> d;
        public List<Vector2Int> tiles = new List<Vector2Int>();
        public GameObject go;
        public bool open;
        public float anim;
        public string id;
    }

    public class Puzzle
    {
        public Dictionary<string, object> d;
        public string type, id;
        public Vector2Int tile;
        public GameObject go;
        public Renderer lamp;
    }

    public class Lever
    {
        public Vector2Int tile;
        public List<Vector2Int> gates = new List<Vector2Int>();
        public float prog, hold;
        public bool done, final;
        public GameObject go;
        public List<GameObject> gateGos = new List<GameObject>();
    }

    public partial class Game : MonoBehaviour
    {
        public static Game I;
        public static readonly bool DEBUG = false;   // set true for chapter keys 1-4 and O = finish step
        const float SEC_PER_MINUTE = 6f;

        public Player player;
        public Level level;
        public readonly List<Enemy> enemies = new List<Enemy>();
        // SESSION QF8: boot (the tape going into the VCR) -> intro (the tape picture) -> title (the menu)
        // -> play. The ending is now glitch -> credits; there is no "THE END" screen any more.
        public string state = "boot";    // boot, intro, title, card, play, dead, cutscene, outro, glitch, credits
        public float creditsT, glitchT, bootT;
        public string menuAction = "";   // a title-menu button was pressed; consumed on the next Update
        float titleHum;                  // the quiet music-box note that plays over the menu
        bool glitched;
        public string ui = "";           // note, keypad, simon, wires, tape, cams
        public bool paused; public bool needClickLock; bool wasUnlockedUI;
        public int chapter;
        public bool animTest, camsForce;
        [System.NonSerialized] public Dictionary<string, object> ch;
        public string dormantFlag;   // the MXs and security bots stay switched off until this flag is set (the memory game)
        public bool MXsDormant { get { return !string.IsNullOrEmpty(dormantFlag) && !Flag(dormantFlag) && !chaseMode; } }
        [System.NonSerialized] public Dictionary<string, bool> flags = new Dictionary<string, bool>();
        public List<string> cards = new List<string>(), parts = new List<string>();
        public int toys, fuses, tapes;
        public bool bone;
        public float noiseRadius, shake, dread, clock, nightT, blackoutT;
        public bool chaseMode, trapDone;
        bool wasInVent;   // SESSION QF2: the vent state last frame, for the hatch and scrape sounds
        public float brightness = 1f;   // pause-menu brightness (saved)
        float darkness;                 // 0 = normal factory, 1 = pitch dark (Omega's chase, blackouts)
        Color fogTint = new Color(0.03f, 0.03f, 0.04f);
        public bool officeShut;
        public float officePower = 100f, officeVisitT = 30f, officeKnockT;
        public string officeWarn = "";
        public int docsGot, docsNeed;
        public float allasCallT;
        readonly List<KeyValuePair<string, KeyValuePair<Color, float>>> wakeNotes = new List<KeyValuePair<string, KeyValuePair<Color, float>>>();

        // QF8: the credits scroll - the cast, then THIRD_PARTY_ASSETS.md line for line.
        public static readonly string[] CreditLines =
        {
            "MX MORTEM",
            "",
            "a game by Adhi Paramkusham",
            "",
            "VOICE CAST",
            "Adhi Shubhang Paramkusham  -  MX Omega 090",
            "Saketh Rudraraju  -  Beginning Narrator / Ly Goodman / Saldgs / MX Hush",
            "Aanya Agarwal  -  MX Omega 030 / MX Vellum / MX Allas",
            "Aayush Agarwal  -  MX Aagar / Dr. Hartley",
            "Inesh Velivela  -  MX X / MX Tick",
            "Vinay Nori  -  MX Echo",
            "Kaushal Naresh Kumar  -  MX Exceller",
            "Kavish Shanmugasundaram  -  MX Kabob",
            "Arya Chandrakumar  -  MX Snickee",
            "",
            "THIRD-PARTY ASSETS",
            "# Third-party assets in MX Mortem",
            "",
            "Everything below is used exactly as licensed. Nothing from the Project Playtime tutorial map",
            "(`project-playtime-tutorial-map.zip`, `PP-M-*.zip`, `Omega3D/reference_pp/`) is included: those files",
            "were reference only.",
            "",
            "## 3D models — collectables (`Assets/MXMortem/Resources/Collectables/`)",
            "",
            "CC BY 4.0 — credit required (from Sketchfab):",
            "",
            "| File | Title | Author | Source |",
            "| --- | --- | --- | --- |",
            "| SF_keycard_a.glb | Keycard | nuff3 | https://sketchfab.com/3d-models/a0033bf027364417a7777d98d03980e1 |",
            "| SF_keycard_b.glb | Simple Keycard | hyrsh | https://sketchfab.com/3d-models/fd8d344f83394987aff12a30d91013fb |",
            "| SF_vhs.glb | VHS Cassette | brianfox | https://sketchfab.com/3d-models/fc7d79e6ce5a463093e24925c7518c93 |",
            "| SF_battery.glb | AA Battery | AspectStudio | https://sketchfab.com/3d-models/2a3d0e9dc5714963af14ce11fdcb7fbc |",
            "| SF_powercell.glb | Sci Fi Power Cell | roger.soucy | https://sketchfab.com/3d-models/814eedf8b7b345948d733f4f923cbecf |",
            "",
            "License for the five above: <https://creativecommons.org/licenses/by/4.0/>",
            "",
            "CC0 — Poly Haven (<https://polyhaven.com>): `rubber_duck_toy`, `clipboard`, `office_notepads`,",
            "`circuit_board` (each with its 1K diffuse / normal / arm textures).",
            "",
            "Made for MX Mortem (original work, no third-party licence): `MX_gear.glb`, `MX_spring.glb`,",
            "`MX_fuse.glb`.",
            "",
            "## Audio (`Assets/MXMortem/Resources/Sounds/`)",
            "",
            "All sounds below are CC0 (public domain) — no attribution legally required, credited as thanks.",
            "",
            "Kenney (<https://kenney.nl>) — Sci-fi Sounds, Impact Sounds, Interface Sounds — CC0.",
            "",
            "Freesound.org (folder | sound id | author | title):",
            "",
            "| Folder | id | Author | Title |",
            "| --- | --- | --- | --- |",
            "| 01 | 537883 | colorsCrimsonTears | Monster roar |",
            "| 01 | 261150 | Chobiboko | Roar.wav |",
            "| 02 | 536761 | egomassive | Growl.ogg |",
            "| 02 | 151215 | OwlStorm | Female Breathing Heavily (2) |",
            "| 02 | 752375 | whirlproductions | Growl (reverb) |",
            "| 03 | 505670 | Breviceps | Robot / Mech movement |",
            "| 03 | 875419 | harrisonlace | Robotic Servo Short Arm Movement |",
            "| 04 | 845047 | MalikArsYasakani | Retro-Styled Footsteps - Metal |",
            "| 05 | 500412 | Fupicat | Scary High Pitched Ghost |",
            "| 05 | 725223 | zombieallen | Metallic Horror Stinger |",
            "| 05 | 725225 | zombieallen | Plucked Horror Stinger |",
            "| 06 | 871722 | zawert | TRUBBLE - Horror Tension Drone |",
            "| 07 | 718443 | Rudmer_Rotteveel | Metal_Hatch_Small_Open_01 |",
            "| 07 | 718442 | Rudmer_Rotteveel | Metal_Hatch_Small_Fumble_Close_01 |",
            "| 07 | 278138 | warrenXG | MetalScrapeLoop2 |",
            "| 07 | 341280 | taure | metal soft scrape |",
            "| 08 | 527422 | MPierluissi | Rope Zip Slow |",
            "| 08 | 741357 | Mish7913 | Metal Clank (Hitting the Lid of the Pan) |",
            "| 08 | 741356 | Mish7913 | Metal Clank (Wobbling) |",
            "| 08 | 185596 | qubodup | Metal and Glass Foley |",
            "| 09 | 844506 | Sadiquecat | Fork cling |",
            "| 09 | 556420 | colorsCrimsonTears | Generator (Synthetic) |",
            "| 11 | 790753 | JWS24 | Factory Ambience |",
            "| 11 | 72091 | JoeDinesSound | Low Frequency Humming Noise |",
            "| 12 | 406197 | kyles | door metal big heavy close |",
            "| 12 | 445976 | Breviceps | Error signal 1 |",
            "| 12 | 48980 | lunardrive | Metal door slam |",
            "| 12 | 536422 | Rudmer_Rotteveel | Setting electronic timer 1 beep |",
            "| 12 | 737753 | XavizardKnight | Creakier door handle opening and closing |",
            "| 13 | 131599 | Echocinematics | Kill switch large breaker switch |",
            "| 13 | 844243 | atp2-kh | Electric power on 1 |",
            "| 13 | 844244 | atp2-kh | Electric failure high voltage power down 2 |",
            "| 13 | 866662 | Hipoidogs | Vintage Edison bulb flicker warm up |",
            "| 14 | 516080 | Marianna Emma | Carillon Happy Birthday music box |",
            "| 15 | 220828 | El Wilk | Turning pages and flipping through pages |",
            "| 16 | 21409 | GreySeraphim | Heart beat |",
            "| 16 | 369017 | PatoBottos | Heartbeats 61 |",
            "| chase | 155139 | Burning-Mir | Action music loop with dark ambient drones |",
            "| chase | 534021 | LookIMadeAThing | Sci-fi ambient drone (8 second loop) |",
            "| LMS | — | owner-supplied | Omega_LMS.mp3 (the character's theme, made for this game) |",
            "",
            "## Faces",
            "",
            "`Resources/Faces/*` — the MX face kits (eye discs with Blink / Wide / Slit shapes, Omega 030's goggle",
            "lens screens and expression sheets) are the owner's own artwork, made for MX Mortem.",
            "",
            "`Resources/Sounds/mx_rain.wav` — Kavish's rain loop, made for this game.",
            "",
            "Animations: Mixamo (Adobe)",
            "Made with Unity",
            "",
            "MX MORTEM",
            "Thanks for playing."
        };
        public const float CreditSpeed = 64f, CreditLineH = 34f;
        public float CreditScrollSeconds { get { return (CreditLines.Length * CreditLineH + 820f) / CreditSpeed; } }

        public void WakeNote(string kind)
        {
            wakeNotes.Add(new KeyValuePair<string, KeyValuePair<Color, float>>(MXData.Name(kind) + " HAS WOKEN UP", new KeyValuePair<Color, float>(MXData.KindColor(kind), Time.time + 4.5f)));
        }

        static Vector2Int PodOf(string kind)
        {
            foreach (var kv in J.D(MXData.Map["pods"]))
            {
                var l = J.L(kv.Value);
                if (l.Count > 1 && J.S(l[1]) == kind) return MXData.Key(kv.Key);
            }
            return new Vector2Int(-1, -1);
        }
        public float bannerT;
        public readonly List<KeyValuePair<string, Color>> warnings = new List<KeyValuePair<string, Color>>();
        readonly Dictionary<Enemy, float> lastDist = new Dictionary<Enemy, float>();

        readonly List<Item> items = new List<Item>();
        readonly List<Lure> lures = new List<Lure>();
        readonly List<PDoor> pdoors = new List<PDoor>();
        readonly List<Puzzle> puzzles = new List<Puzzle>();
        readonly List<Lever> levers = new List<Lever>();
        List<Dictionary<string, object>> events = new List<Dictionary<string, object>>();
        List<Dictionary<string, object>> ambushes = new List<Dictionary<string, object>>();
        readonly HashSet<Vector2Int> squeak = new HashSet<Vector2Int>();
        readonly List<Vector3> trail = new List<Vector3>();
        float trailT, exitMsgT, squeakT;
        int itemUid, itemSpawnUid;

        // Run-wide progress. A "run" is one playthrough from part 1 to the ending; nothing here is
        // written to PlayerPrefs. These sets only grow, so dying after a checkpoint cannot un-solve
        // a puzzle or un-collect an item.
        readonly HashSet<string> persistentFlags = new HashSet<string>();
        readonly HashSet<string> runFlagNames = new HashSet<string>();
        readonly HashSet<string> collectedItems = new HashSet<string>();
        readonly Dictionary<string, int> runBankFill = new Dictionary<string, int>();
        readonly List<int> seenChapters = new List<int>();

        Transform chRoot;
        GameObject officeDoor;
        Transform officeShutter;
        Collider officeShutterCol;
        readonly List<Renderer> officeBeacons = new List<Renderer>();
        float officeDrop;   // 0 = up, 1 = shut
        Dictionary<string, object> checkpoint;
        GameObject ghost;
        float ghostT;

        // messages
        public string msg = "", sub = "", subWho = "";
        public float msgT, subT;

        // post-processing
        Vignette vignette;
        ColorAdjustments colorAdj;

        static readonly Vector2Int OFFICE_DOOR = new Vector2Int(7, 26);
        static readonly Vector2Int OFFICE_OUT = new Vector2Int(8, 26);
        static readonly RectInt OFFICE_RECT = new RectInt(2, 23, 5, 6);

        // ---------------------------------------------------------------- boot
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<Game>() == null) new GameObject("MX Mortem").AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            // switch off whatever the template scene came with (camera, sun, listener)
            foreach (var c in FindObjectsByType<Camera>()) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>()) l.gameObject.SetActive(false);
            foreach (var a in FindObjectsByType<AudioListener>()) a.enabled = false;

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.065f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.045f;
            RenderSettings.fogColor = new Color(0.01f, 0.01f, 0.015f);
            RenderSettings.reflectionIntensity = 0.2f;

            MXData.Load();
            IndexRunWideFlags();
            level = new GameObject("Level").AddComponent<Level>();
            level.transform.SetParent(transform, false);
            level.Build();
            Sfx.Init(gameObject);
            player = Player.Create(transform);
            player.sensitivity = PlayerPrefs.GetFloat("mx_sens2", Player.SENS_DEFAULT);   // degrees-per-pixel scale: 100 % = Minecraft/Roblox-like feel
            brightness = PlayerPrefs.GetFloat("mx_bright", 1f);
            textScale = PlayerPrefs.GetFloat("mx_text", 0.8f);
            subsOn = PlayerPrefs.GetInt("mx_subs", 1) == 1;
            objOn = PlayerPrefs.GetInt("mx_obj", 1) == 1;
            hintsOn = PlayerPrefs.GetInt("mx_hints", 1) == 1;
            player.invertY = PlayerPrefs.GetInt("mx_invy", 0) == 1;
            player.fov = PlayerPrefs.GetFloat("mx_fov", 72f);
            Sfx.master = PlayerPrefs.GetFloat("mx_vol", 1f);
            Sfx.music = PlayerPrefs.GetFloat("mx_volm", 1f);
            Sfx.sfx = PlayerPrefs.GetFloat("mx_vols", 1f);
            Sfx.ApplyVolumes();
            ApplyQuality(PlayerPrefs.GetInt("mx_qual", 1), false);
            Screen.fullScreen = PlayerPrefs.GetInt("mx_full", Screen.fullScreen ? 1 : 0) == 1;
            LoadGfx();
            BuildPost();
            BuildOfficeDoor();
            StartChapter(0, false);
            // SESSION QF8: the game opens on the 3D boot shot (cassette into the VCR, camera pushing
            // into the screen), then the tape picture, then the title menu. The old instant title is gone.
            state = "boot"; bootT = 0f;
            Boot3D.Build(transform);
            if (PlayerPrefs.GetInt("mx_tour", 0) == 1) StartCoroutine(Tour());
        }

        public static void EnablePost(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }

        void BuildPost()
        {
            var go = new GameObject("PostFX");
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 50f;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            vignette = prof.Add<Vignette>(true);
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(Color.black);
            colorAdj = prof.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.35f);
            colorAdj.saturation.Override(-12f);
            colorAdj.contrast.Override(18f);
            var grain = prof.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.22f);
            var bloom = prof.Add<Bloom>(true);
            bloom.intensity.Override(0.7f);
            bloom.threshold.Override(0.95f);
            var ca = prof.Add<ChromaticAberration>(true);
            ca.intensity.Override(0.08f);
            // filmic tone mapping: brighter highlights roll off softly, like a real camera
            var tm = prof.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            var wb = prof.Add<WhiteBalance>(true);
            wb.temperature.Override(-6f);
            vol.sharedProfile = prof;
        }

        void BuildOfficeDoor()
        {
            officeDoor = new GameObject("OfficeDoor");
            officeDoor.transform.SetParent(transform, false);
            officeDoor.transform.position = MX.W(OFFICE_DOOR);
            officeDoor.transform.rotation = Quaternion.Euler(0, 90, 0);
            // a heavy security shutter: steel rails and a header box stay put, the ribbed shutter drops down from the ceiling
            var steel = MX.Mat(new Color(0.33f, 0.34f, 0.37f), 0.55f, 0f, 0.85f);
            var dark = MX.Mat(new Color(0.12f, 0.12f, 0.13f), 0.5f, 0f, 0.8f);
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            var blk = MX.Mat(new Color(0.06f, 0.06f, 0.07f), 0.45f);
            var t = officeDoor.transform;
            foreach (float sx in new[] { -MX.S * 0.5f - 0.04f, MX.S * 0.5f + 0.04f })
                foreach (float sz in new[] { -0.2f, 0.2f })
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(sx, 1.65f, sz), new Vector3(0.14f, 3.3f, 0.1f), dark);
            foreach (float sz in new[] { -0.24f, 0.24f })
            {
                MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 3.35f, sz), new Vector3(MX.S + 0.4f, 0.45f, 0.12f), steel);
                var sign = MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 3.35f, sz * 1.27f), new Vector3(1.3f, 0.26f, 0.01f), MX.Mat(new Color(0.85f, 0.1f, 0.1f), 0.4f, 0.4f));
                var tx = MX.Text(t, new Vector3(0, 3.35f, sz * 1.3f), "SECURITY", Color.white, 0.02f, 96);
                if (sz > 0f) tx.transform.localRotation = Quaternion.Euler(0, 180, 0);
                officeBeacons.Add(MX.Prim(PrimitiveType.Sphere, t, new Vector3(0.85f, 3.35f, sz * 1.3f), Vector3.one * 0.14f, dark).GetComponent<Renderer>());
            }
            officeShutter = new GameObject("shutter").transform;
            officeShutter.SetParent(t, false);
            officeShutter.localPosition = new Vector3(0, 3.0f, 0);   // starts raised into the ceiling
            officeShutterCol = MX.Prim(PrimitiveType.Cube, officeShutter, new Vector3(0, 1.6f, 0), new Vector3(MX.S, 3.2f, 0.16f), steel, true).GetComponent<Collider>();
            for (int i = 0; i < 9; i++)
                foreach (float sz in new[] { -0.09f, 0.09f })
                    MX.Prim(PrimitiveType.Cube, officeShutter, new Vector3(0, 0.55f + i * 0.33f, sz), new Vector3(MX.S - 0.04f, 0.08f, 0.03f), dark);
            for (int i = 0; i < 8; i++)
                foreach (float sz in new[] { -0.085f, 0.085f })
                    MX.Prim(PrimitiveType.Cube, officeShutter, new Vector3(-MX.S * 0.5f + 0.125f + i * 0.25f, 0.17f, sz), new Vector3(0.25f, 0.3f, 0.02f), i % 2 == 0 ? yel : blk);
            foreach (float sz in new[] { -0.1f, 0.1f })
                MX.Prim(PrimitiveType.Cube, officeShutter, new Vector3(0, 0.02f, sz), new Vector3(MX.S, 0.05f, 0.05f), MX.Mat(new Color(0.08f, 0.08f, 0.08f), 0.2f));   // rubber seal
        }

        // ---------------------------------------------------------------- chapters
        // Used when the ending loops back to a fresh playthrough. Nothing is saved on disk.
        void ResetRun()
        {
            if (state == "credits") ClearSave();
            persistentFlags.Clear();
            collectedItems.Clear();
            runBankFill.Clear();
            seenChapters.Clear();
            valves.Clear();
            cards.Clear();
            parts.Clear();
            toys = fuses = tapes = 0;
            bone = false;
            cells = 0;
            carriedTapes.Clear();
            docsGot = 0;
            player.hasLaserTool = player.hasGrapple = player.hasMagnet = false;
        }

        public void StartChapter(int i, bool showCard)
        {
            MXData.Load();
            if (MXData.Chapters == null || MXData.Chapters.Count == 0) return;
            i = Mathf.Clamp(i, 0, MXData.Chapters.Count - 1);
            chapter = i;
            if (!seenChapters.Contains(i)) seenChapters.Add(i);
            ch = J.D(MXData.Chapters[i]);
            if (chRoot != null) Destroy(chRoot.gameObject);
            chRoot = new GameObject("Hour" + (i + 1)).transform;
            chRoot.SetParent(transform, false);
            enemies.Clear();
            items.Clear();
            lures.Clear();
            pdoors.Clear();
            puzzles.Clear();
            pads.Clear(); screens.Clear(); marquees.Clear(); roundLamps.Clear(); simonP = null; keyP = null; hoverPad = null; simonPhase = "";
            levers.Clear();
            trail.Clear();
            squeak.Clear();
            ResetSetPieces();
            flags = new Dictionary<string, bool>();
            foreach (var pf in J.L(J.Get(ch, "preset"))) flags[J.S(pf)] = true;
            // Chapter presets are the *starting* state; anything the player has solved or picked up
            // earlier in this run stays solved.
            foreach (var f in persistentFlags) flags[f] = true;
            dormantFlag = null;
            foreach (var o in J.L(J.Get(ch, "puzzles"))) { var pd = J.D(o); if (J.GS(pd, "type") == "simon" && chapter == 0) dormantFlag = J.GS(pd, "flag"); }   // QF12: only Part 1 keeps the cast dormant; later parts are live
            bool freshRun = collectedItems.Count == 0 && persistentFlags.Count == 0;
            if (J.Has(ch, "tutorial") && freshRun)
                player.hasLaserTool = player.hasGrapple = player.hasMagnet = false;
            else if (!J.Has(ch, "tutorial") && !Flag("got_laser") && !Flag("got_hands") && !Flag("got_grapple"))
                player.hasLaserTool = player.hasGrapple = player.hasMagnet = true;   // debug jumps straight to a later part
            clock = 0f; nightT = 0f; blackoutT = 0f; dread = 0f;
            chaseMode = false; trapDone = false; allasCallT = 0f; scareArea = "";
            officeShut = false; officePower = 100f; officeVisitT = 30f; officeWarn = "";
            ui = ""; msg = ""; sub = "";
            // SESSION QF10: every chapter starts with a fresh objective notification and the 8 s
            // controls introduction (which only ever plays in Part 1).
            objT = 0f; objLast = ""; objForce = true; hudPlayT = 0f;
            ResetVellumEncounter();
            // A part can only start once the factory exists. Awake builds it, but the reference lives in a
            // serialized field, so a cold domain (Enter Play Mode with reload disabled) or an interrupted
            // Awake leaves it null and every chapter start throws here. Recover instead of dying on it.
            if (level == null || level.dynBlock == null)
            {
                Debug.LogWarning("MX Mortem: level reference was cold when part " + (i + 1) + " started; rebuilding it.");
                if (level == null) level = FindAnyObjectByType<Level>();
                if (level == null)
                {
                    level = new GameObject("Level").AddComponent<Level>();
                    level.transform.SetParent(transform, false);
                }
                level.Build();
            }
            for (int x = 0; x < level.W; x++) for (int y = 0; y < level.H; y++) level.dynBlock[x, y] = level.staticBlock != null && level.staticBlock[x, y];
            level.blackout = false;

            var p = player;
            p.stamina = 100f; p.battery = 100f; p.flashOn = true; p.hidden = false; p.locker = null; p.maskOn = false; p.maskTime = Player.MASK_MAX;
            p.handsCharge = 0f; p.fear = 0f; p.laserShots = Player.LASER_MAX;
            p.Teleport(MX.W(J.T(ch["start"])));
            p.Face(Vector3.forward);

            foreach (var o in J.L(J.Get(ch, "doors"))) MakePDoor(J.D(o));
            ResetMech(J.Has(ch, "tutorial"));
            // Rebuild every puzzle encountered so far, not just this chapter's. Finished puzzles
            // therefore stay in the world for the rest of the run, with their solved state intact.
            var puzzleIds = new HashSet<string>();
            foreach (int pc in seenChapters)
                foreach (var o in J.L(J.Get(J.D(MXData.Chapters[pc]), "puzzles")))
                {
                    var pd = J.D(o);
                    if (puzzleIds.Add(J.GS(pd, "id"))) MakePuzzle(pd);
                }
            BuildPowerLines();
            docsNeed = 0;
            foreach (var o in J.L(J.Get(ch, "items")))
            {
                var l = J.L(o);
                var nit = AddItem(J.S(l[0]), J.T(l[1]), false, l.Count > 2 ? J.I(l[2]) : 0);
                if (l.Count > 3) { nit.pos.y = J.F(l[3]) + 0.25f; nit.raised = true; if (nit.ring != null) nit.ring.SetActive(false); }   // up on a ledge / platform
                if (J.S(l[0]) == "doc") docsNeed++;
            }
            bool lightsOn = J.Has(ch, "lights_on");
            RenderSettings.ambientLight = lightsOn ? new Color(0.2f, 0.19f, 0.18f) : new Color(0.05f, 0.05f, 0.065f);
            RenderSettings.fogDensity = lightsOn ? 0.025f : 0.045f;
            foreach (var o in J.L(J.Get(ch, "tapes")))
            {
                var l = J.L(o);
                if (l.Count > 2)
                {
                    // a cassette somewhere, and its numbered VHS station somewhere else
                    AddItem("cassette", J.T(l[1]), false, J.I(l[0]));
                    AddItem("tape", J.T(l[2]), false, J.I(l[0]));
                    if (tapeTVs.Count > 0) tapeTVs[tapeTVs.Count - 1].needCassette = true;
                }
                else AddItem("tape", J.T(l[1]), false, J.I(l[0]));
            }
            foreach (var o in J.L(J.Get(ch, "batteries"))) AddItem("battery", J.T(o), false, 0);
            foreach (var o in J.L(J.Get(ch, "squeak"))) squeak.Add(J.T(o));
            foreach (var o in J.L(J.Get(ch, "enemies")))
            {
                var l = J.L(o);
                enemies.Add(Enemy.Spawn(J.S(l[0]), J.T(l[1]), chRoot, l.Count > 2 ? J.S(l[2]) : null, true));
            }
            // the night starts with the MXs asleep in their pods in the MX Center; they wake up one by one
            wakeNotes.Clear();
            var kindsHere = new HashSet<string>();
            int sleepers = 0;
            foreach (var e in enemies)
            {
                kindsHere.Add(e.kind);
                var pod = PodOf(e.kind);
                if (pod.x >= 0) { e.Sleep(pod, 4f + sleepers * 1.8f + Random.Range(0f, 2f)); sleepers++; }   // everyone is up and roaming within ~15 s
            }
            foreach (var kv in level.podModels) level.ShowPodModel(kv.Key, !kindsHere.Contains(kv.Key));
            foreach (var kv in level.stageModels) if (kv.Value != null) kv.Value.SetActive(!kindsHere.Contains(kv.Key));   // same rule for the stage figures
            events = new List<Dictionary<string, object>>();
            foreach (var o in J.L(J.Get(ch, "events"))) events.Add(J.Copy(J.D(o)));
            // exit marker
            if (J.Has(ch, "lift")) BuildLift();   // a real service lift you step into
            else if (!J.Has(ch, "no_exit_marker"))
            {
                MX.Prim(PrimitiveType.Cylinder, chRoot, MX.W(J.T(ch["exit"]), 0.02f), new Vector3(MX.S * 0.8f, 0.02f, MX.S * 0.8f), MX.Mat(new Color(0.15f, 0.8f, 0.3f), 0.3f, 1.5f));
                MX.Text(chRoot, MX.W(J.T(ch["exit"]), 2.4f), "EXIT", new Color(0.4f, 1f, 0.5f), 0.1f).gameObject.AddComponent<Billboard>();
            }
            UpdatePDoors(true);
            ApplyGfx();                                          // this part's lights follow the graphics preset
            checkpoint = SaveCheckpoint(); SaveProgress();
            state = "play";                                   // no more "press ENTER" title screen: the part title fades in over the game
            
        }

        public string TimeText()
        {
            int hour = J.GI(ch, "hour");
            int m = Mathf.FloorToInt(clock / SEC_PER_MINUTE);
            int h = hour + m / 60;
            int hh = h % 12 == 0 ? 12 : h % 12;
            return string.Format("{0}:{1:00} AM", hh, m % 60);
        }

        // ---------------------------------------------------------------- flags
        // Only puzzle and pickup flags survive a chapter rebuild. Set-piece flags (lift, finale,
        // events) are intentionally chapter-scoped.
        void IndexRunWideFlags()
        {
            runFlagNames.Clear();
            for (int i = 0; i < MXData.Chapters.Count; i++)
            {
                var c = J.D(MXData.Chapters[i]);
                foreach (var o in J.L(J.Get(c, "puzzles")))
                {
                    var d = J.D(o);
                    string f = J.GS(d, "flag"); if (!string.IsNullOrEmpty(f)) runFlagNames.Add(f);
                    f = J.GS(d, "group"); if (!string.IsNullOrEmpty(f)) runFlagNames.Add(f);
                    string door = J.GS(d, "door"); if (!string.IsNullOrEmpty(door)) runFlagNames.Add("door_" + door);
                    string id = J.GS(d, "id");
                    if (J.GS(d, "type") == "assembler" && !string.IsNullOrEmpty(id)) runFlagNames.Add("parts_" + id);
                }
                foreach (var o in J.L(J.Get(c, "doors")))
                {
                    var d = J.D(o);
                    if (J.Has(d, "card")) runFlagNames.Add("door_" + J.GS(d, "id"));
                }
                foreach (var o in J.L(J.Get(c, "items")))
                {
                    string tp = J.S(J.L(o)[0]);
                    if (tp.StartsWith("card_")) runFlagNames.Add(tp);
                }
            }
            runFlagNames.Add("docs_done");
            runFlagNames.Add("got_mask");
            runFlagNames.Add("got_laser");
            runFlagNames.Add("got_hands");
            runFlagNames.Add("got_grapple");
            runFlagNames.Add("got_exitkey");
        }

        bool IsRunWideFlag(string f)
        {
            return !string.IsNullOrEmpty(f) && !f.StartsWith("_ev") && f != "lights_tour" && runFlagNames.Contains(f);
        }

        public bool Flag(string f) { return !string.IsNullOrEmpty(f) && flags.ContainsKey(f) && flags[f]; }

        public void SetFlag(string f)
        {
            if (string.IsNullOrEmpty(f) || Flag(f)) return;
            flags[f] = true;
            if (IsRunWideFlag(f)) persistentFlags.Add(f);
            // SESSION QF10: a cache puzzle pays out the moment its flag is set, once.
            foreach (var p in puzzles)
                if (p != null && J.GS(p.d, "flag") == f && J.Has(p.d, "give")) { GiveReward(J.GS(p.d, "give")); break; }
            UpdatePDoors(false);
            // a step done out of order (something poked early) never becomes the checkpoint or the Continue save:
            // dying or quitting after it would put you in a later scene without what it needs
            { var stp = J.L(J.Get(ch, "steps")); bool inOrder = true;
              for (int si = 0; si < stp.Count; si++)
              {
                  string sf = J.GS(J.D(stp[si]), "flag");
                  if (sf == f) { if (inOrder && !chaseMode) { checkpoint = SaveCheckpoint(); SaveProgress(); } break; }
                  if (!string.IsNullOrEmpty(sf) && !Flag(sf)) inOrder = false;
              } }
        }

        public int StepIndex()
        {
            var steps = J.L(J.Get(ch, "steps"));
            for (int i = 0; i < steps.Count; i++)
            {
                var st = J.D(steps[i]);
                // SESSION QF10: optional cache puzzles are objectives the pause menu lists, but they
                // are never the HUD's current objective and never hold the chapter up.
                if (J.GI(st, "optional") != 0) continue;
                if (!Flag(J.GS(st, "flag"))) return i;
            }
            return steps.Count;
        }

        public string Objective()
        {
            string save = "";
            if (chaseMode) return (trapDone ? "Get to the EXIT!" : "RUN! Reach the lobby and hold E at the shutter lever") + save;
            var steps = J.L(J.Get(ch, "steps"));
            int i = StepIndex();
            if (i < steps.Count) return ViewModel.Hint(J.GS(J.D(steps[i]), "text"));
            if (MXData.Chapters == null || MXData.Chapters.Count == 0) return "Head for the EXIT.";
            if (chapter + 1 >= MXData.Chapters.Count) return "Go through the secret door in the Greenhouse's north wall.";
            return "Head for the EXIT.";
        }

        public void Say(string s, float t = 3f) { msg = s; msgT = t; msgCol = Color.white; }

        // SESSION QF10: what a solved optional cache hands over
        void GiveReward(string kind)
        {
            switch (kind)
            {
                case "battery":
                    player.battery = 100f; player.laserShots = Player.LASER_MAX;
                    Say("Cache: a charged battery. Flashlight and laser topped up.", 4f);
                    break;
                case "toy":
                    toys++;
                    Say("Cache: a spare squeaky toy. Press Q to throw it.", 4f);
                    break;
                case "fuse":
                    fuses++;
                    Say("Cache: a spare fuse (" + fuses + ").", 4f);
                    break;
                case "tape":
                    int tapeMax = J.L(J.Get(ch, "tapes")).Count;
                    if (tapes < tapeMax) tapes++;
                    else { player.battery = 100f; }
                    Say("Cache: a spare VHS tape for the collection.", 4f);
                    break;
            }
            Sfx.Play("chime", 1f);
        }

        // QF4: a line with its own colour (tape speakers keep their colour in the HUD subtitle too)
        public void SayC(string s, float t, Color c) { msg = s; msgT = t; msgCol = c; }

        // QF4: Saldgs' recorded lines. Each beat fires its line once per run.
        readonly System.Collections.Generic.HashSet<string> saidLines = new System.Collections.Generic.HashSet<string>();
        // QF12: Allas over the speakers (line 1..22 of the script), once per run
        public void AllasLine(int n) { SalLine("allas_" + n.ToString("00")); }
        public void SalLine(string id, float vol = 1f)
        {
            if (!saidLines.Add(id)) return;
            if (MXVoice.SalBusy()) { voiceQ.Add(new KeyValuePair<string, float>(id, vol)); return; }
            MXVoice.Sal(id, vol);
        }
        // lines that arrive while another recorded line is talking wait their turn instead of cutting it off
        readonly List<KeyValuePair<string, float>> voiceQ = new List<KeyValuePair<string, float>>();
        readonly List<KeyValuePair<string, string>> speakQ = new List<KeyValuePair<string, string>>();
        void TickVoiceQ()
        {
            if (voiceQ.Count > 0 && !MXVoice.SalBusy()) { var q = voiceQ[0]; voiceQ.RemoveAt(0); MXVoice.Sal(q.Key, q.Value); }
            if (speakQ.Count > 0 && subT <= 0.5f && state == "play") { var q = speakQ[0]; speakQ.RemoveAt(0); Speak(q.Key, q.Value); }
        }

        // QF12: scripted subtitle -> recorded line (Allas / Omega)
        static readonly Dictionary<string, string> LINE_CLIPS = new Dictionary<string, string>
        {
            { "You're under the kitchen. The vents lead to the Security Office.", "allas_07" },
            { "I'm on the speakers, Saldgs. Power the shutter first. The entrance socket still works.", "allas_02" },
            { "That voice... Stay away from Omega. Please.", "allas_03" },
            { "The red keycard! The Theater's memory board runs the old doors.", "allas_04" },
            { "Good! The Pups think you're one of them. Masks don't fool everyone, though.", "allas_05" },
            { "You turned the lights back on. Now they can all see you.", "allas_06" },
            { "I opened the Security Office for you. Watch your back. Hush moves when you don't look.", "allas_08" },
            { "Omega 090 was the first of them. Nobody knows who's inside him. Omega 030 came right after, and she still thinks it's 1993.", "allas_09" },
            { "...Saldgs? I... I can see again. GO!", "allas_19" },
            { "...Saldgs? You actually came.", "allas_20" },
            { "Thank you. Really. I don't need you anymore.", "allas_21" },
            { "Bye-bye, Saldgs.", "allas_22" },
            { "YOU CAN'T RIDE AWAY FROM ME, SALDGS!", "omega_13" },
            { "SALD-", "omega_14" }, { "SAAALDGS!", "omega_15" }, { "GOT YOU.", "omega_16" }, { "SALDGS!!!", "omega_17" },
            { "Saldgs! Welcome back to the show.", "omega_18" },
        };
        public void LineVoice(string text) { string id; if (text != null && LINE_CLIPS.TryGetValue(text, out id)) SalLine(id); }

        public void Speak(string who, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (subT > 0.5f) { if (speakQ.Count < 6) speakQ.Add(new KeyValuePair<string, string>(who, text)); return; }
            LineVoice(text);
            msg = ""; msgT = 0f;   // dialogue supersedes a system message so they cannot overlap
            if (who == "allas") SalLine("saldgs_13", 0.9f);   // QF4: the first time Allas speaks
            subWho = who;
            sub = text;
            subT = 3.5f;
            { string cid; AudioClip cc; if (LINE_CLIPS.TryGetValue(text, out cid) && (cc = MXVoice.Clip(cid)) != null) subT = Mathf.Max(3.5f, cc.length + 0.6f); }
        }

        public void Shake(float a) { shake = Mathf.Max(shake, a); }

        // QF8: the boot shot is done - the tape picture (intro_vo + the INTRO pages + the 41.2 s glitch)
        // now fills the screen, exactly like an in-game VHS TV.
        public void BeginTape()
        {
            if (Boot3D.I != null) Boot3D.I.Stop();
            if (player != null && player.cam != null) player.cam.enabled = true;
            state = "intro"; introPage = 0; introVo = false; introT = 0f;
        }

        // QF8: kept for the editor test helper (Editor/ClaudeTools.cs), which opened the tape directly.
        public void BeginNewGame() { BeginTape(); }

        // QF8: every way out of the tape picture, the glitch and the credits lands on the title menu.
        public void GoTitle()
        {
            state = "title"; paused = false; gfxOpen = false; menuAction = ""; titleGuard = Time.unscaledTime + 0.6f;
            creditsT = 0f; glitchT = 0f; titleHum = 0f;
            if (Boot3D.I != null) Boot3D.I.Stop();
            if (player != null && player.cam != null) player.cam.enabled = true;
            MXVoice.SalStop();                      // the voiceover never talks over the menu
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        // QF8: PLAY - Part 1 exactly as New Game started it, minus the tape intro.

        // ---------------------------------------------------------------- continue (saved progress)
        [System.Serializable]
        class SaveData
        {
            public int chapter; public string[] pflags, collected, cards, parts; public int toys, fuses, tapes, cells;
            public bool bone, laser, grapple, magnet; public string[] bankK; public int[] bankV; public int[] mtapes;
        }
        public static bool HasSave() { return PlayerPrefs.HasKey("mx_save"); }
        public static void ClearSave() { PlayerPrefs.DeleteKey("mx_save"); PlayerPrefs.Save(); }

        void SaveProgress()
        {
            if (player == null) return;
            try
            {
                var d = new SaveData { chapter = chapter, pflags = new List<string>(persistentFlags).ToArray(), collected = new List<string>(collectedItems).ToArray(),
                    cards = cards.ToArray(), parts = parts.ToArray(), toys = toys, fuses = fuses, tapes = tapes, cells = cells, bone = bone,
                    laser = player.hasLaserTool, grapple = player.hasGrapple, magnet = player.hasMagnet, mtapes = new List<int>(carriedTapes).ToArray() };
                var k = new List<string>(); var v = new List<int>();
                foreach (var kv in runBankFill) { k.Add(kv.Key); v.Add(kv.Value); }
                d.bankK = k.ToArray(); d.bankV = v.ToArray();
                PlayerPrefs.SetString("mx_save", JsonUtility.ToJson(d)); PlayerPrefs.Save();
            }
            catch (System.Exception e) { Debug.LogWarning("save failed: " + e.Message); }
        }

        public void ContinueGame()
        {
            if (!HasSave()) { BeginGame(); return; }
            SaveData d;
            try { d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString("mx_save")); } catch { BeginGame(); return; }
            if (d == null) { BeginGame(); return; }
            ResetRun();
            saidLines.Clear();
            foreach (var f in d.pflags) persistentFlags.Add(f);
            foreach (var c in d.collected) collectedItems.Add(c);
            cards.AddRange(d.cards); parts.AddRange(d.parts);
            toys = d.toys; fuses = d.fuses; tapes = d.tapes; cells = d.cells; bone = d.bone;
            foreach (var t in d.mtapes) carriedTapes.Add(t);
            for (int i = 0; d.bankK != null && i < d.bankK.Length; i++) runBankFill[d.bankK[i]] = d.bankV[i];
            StartChapter(d.chapter, false);
            player.hasLaserTool = d.laser; player.hasGrapple = d.grapple; player.hasMagnet = d.magnet;
            state = "play";
        }

        public void BeginGame()
        {
            saidLines.Clear();                      // a new run gets every line again
            ClearSave();
            ResetRun();
            StartChapter(0, false);
            var c0 = J.D(MXData.Chapters[0]);
            if (J.Has(c0, "start_cutscene")) StartCutscene(J.GS(c0, "start_cutscene"), "card");
            else state = "play";
        }

        // QF8: the ending's tape-tear, then the credits scroll.
        public void EnterCredits() { state = "credits"; creditsT = 0f; glitchT = 0f; MXVoice.SalStop(); }

        // ---------------------------------------------------------------- update
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (state != "boot" && Boot3D.I != null && Boot3D.I.cam != null && Boot3D.I.cam.enabled) Boot3D.I.Stop();
            // QF9: a death or a tour during the boot shot used to leave the player camera switched off, and
            // every frame after it was a black screen behind the HUD.
            if (state != "boot" && player != null && player.cam != null && !player.cam.enabled) player.cam.enabled = true;
            TickFps();
            if (Inp.Down(K.U)) Sfx.SetMute(!Sfx.muted);
            bool lockCursor = (state == "play" && (ui == "" || (ui == "crank" && !CrankNeedsCursor())) && !paused) || state == "finale";
            // leaving the pause menu (or anything else) puts the mouse back on the crosshair: if the OS/browser let go of the
            // lock (Esc does that), re-request it, and on the first click when a browser demands a user gesture first
            needClickLock = false;
            if (lockCursor && wasUnlockedUI) { Cursor.lockState = CursorLockMode.None; }   // toggle so Unity re-issues the lock
            wasUnlockedUI = !lockCursor;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
            if (lockCursor && Cursor.lockState != CursorLockMode.Locked) needClickLock = true;
            if (lockCursor && (Inp.MouseDown(0) || Inp.MouseDown(1))) { Cursor.lockState = CursorLockMode.None; Cursor.lockState = CursorLockMode.Locked; }

            switch (state)
            {
                case "boot":
                    // QF8: the cassette goes into the VCR and the camera pushes into the glass; ENTER,
                    // SPACE or a click skips the whole shot straight to the menu.
                    if (player != null && player.cam != null && player.cam.enabled) player.cam.enabled = false;
                    bootT += Time.unscaledDeltaTime;
                    if (Boot3D.I != null) Boot3D.I.Tick(Time.unscaledDeltaTime);
                    if (Inp.Down(K.Enter) || Inp.Down(K.Space) || Inp.MouseDown(0)) { BeginTape(); return; }
                    if (bootT > 4.2f || (Boot3D.I != null && Boot3D.I.done)) BeginTape();
                    return;
                case "title":
                    if (Time.unscaledTime < titleGuard) { menuAction = ""; return; }
                    if (paused) { if (Inp.Down(K.Esc)) { paused = false; gfxOpen = false; } return; }
                    if (!string.IsNullOrEmpty(menuAction))
                    {
                        string act = menuAction; menuAction = "";
                        if (act == "play") BeginGame();
                        else if (act == "continue") ContinueGame();
                        else if (act == "options") { paused = true; gfxOpen = false; }
                        else if (act == "credits") EnterCredits();
                        return;
                    }
                    if (Time.unscaledTime > titleHum) { Sfx.Play("omega", 0.2f); titleHum = Time.unscaledTime + 9.5f; }
                    if (Inp.Down(K.Enter) || Inp.Down(K.Space)) menuAction = HasSave() ? "continue" : "play";
                    return;
                case "intro":
                    // SESSION QF4: the intro runs on intro_vo's own clock. The recording already carries its
                    // glitch, the tape-death and the stinger, so the pages (41.2 s), the dead picture (50.2 s)
                    // and the MX MORTEM title card (50.66 s) are timed to it. ENTER skips to the part.
                    if (!introVo) { introVo = true; introT = 0f; MXVoice.Sal("intro_vo", 1f); }
                    else
                    {
                        // Locked to the voiceover's own clock, so the level-build hitch on New Game (one long
                        // frame) can't skip the intro ahead. Without audio (muted), advance by capped frame time.
                        float vt = MXVoice.SalTime("intro_vo");
                        if (vt >= 0f) introT = Mathf.Max(introT, vt);
                        else introT += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                    }
                    // QF8: the tape picture is a boot sequence - ENTER skips it, and at the "...welcome
                    // toooo" stinger (50.66 s) it cuts hard to the title menu.
                    if (introT > 3f && (Inp.Down(K.Enter) || Inp.Down(K.Space) || Inp.MouseDown(0))) { GoTitle(); return; }
                    {
                        int np = Mathf.Max(1, J.L(MXData.Story["INTRO"]).Count);
                        // QF10: page starts measured from intro_vo.wav (the silence between the spoken paragraphs:
                        // 6.2-7.1, 16.2-17.1, 29.0-29.6 s, and the glitch at 41.2 s). Equal slices of 41.2 s
                        // put each page on screen seconds before or after it was spoken.
                        if (np == 5)
                        {
                            introPage = introT >= 41.2f ? 4 : introT >= 29.4f ? 3 : introT >= 16.6f ? 2 : introT >= 6.5f ? 1 : 0;
                        }
                        else introPage = Mathf.Clamp((int)(introT / (INTRO_GLITCH / np)), 0, np - 1);
                    }
                    if (introT >= INTRO_TITLE) { GoTitle(); return; }
                    return;
                case "card":
                    if (Inp.Down(K.Enter) || Inp.Down(K.Space) || Inp.MouseDown(0)) state = "play";
                    return;
                case "dead":
                    deadT += dt;
                    shake = Mathf.Max(0f, shake - dt);
                    if (fnaf != null) fnaf.Tick(deadT); else if (js != null) js.Tick(deadT); else TickDeathScare(deadT);
                    if (deadT > SCARE_LEN && fnaf != null) { fnaf.Stop(); Destroy(fnaf.gameObject); fnaf = null; }
                    if (deadT > SCARE_LEN && js != null) { js.Stop(); Destroy(js.gameObject); js = null; }
                    if (deadT > SCARE_LEN && scare != null) { StruggleEnd(); Destroy(scare); scare = null; }
                    if (deadT > SCARE_LEN + 0.05f && (Inp.Down(K.R) || Inp.Down(K.Enter) || Inp.Down(K.Space))) RestartFromCheckpoint();
                    return;
                case "cutscene":
                    TickCutscene(dt);
                    return;
                case "cinema":
                    TickCinema(dt);
                    return;
                case "finale":
                    TickFinale(dt);
                    return;

                case "glitch":
                    // QF8: no "THE END" card - two and a half seconds of torn tape, then the credits.
                    if (glitchT == 0f && !glitched) { glitched = true; Sfx.Play("scream", 0.9f, 0.55f); Sfx.Play("stinger", 1f, 0.5f); }
                    glitchT += Time.unscaledDeltaTime;
                    if (glitchT > 2.5f || Inp.Down(K.Esc) || Inp.Down(K.Enter)) { glitched = false; EnterCredits(); }
                    return;
                case "credits":
                    creditsT += Time.unscaledDeltaTime;
                    if (Inp.Down(K.Esc) || creditsT > CreditScrollSeconds) { ResetRun(); GoTitle(); }
                    return;
                case "end":
                    if (Inp.Down(K.Enter)) { ResetRun(); GoTitle(); }
                    return;
            }
            if (Inp.Down(K.Esc) || Inp.Down(K.P) || (Inp.Down(K.Tab) && !secDeskOpen && ui != "cams"))
            {
                if (waitKey) { waitKey = false; return; }
                if (paused && (invOpen || keysOpen)) { invOpen = false; keysOpen = false; return; }
                if (secDeskOpen) { CloseDeskCams(); return; }
                if (ui != "" && ui != "cams") { if (vwE == null) CloseUI(); }
                else if (paused && gfxOpen) gfxOpen = false;
                else { paused = !paused; gfxOpen = false; }
            }
            if (paused) { Time.timeScale = 0f; return; }
            // hit-stop: when a big blow lands in a death fight, time "hangs" for a few hundredths of a second
            if (state == "dead" && sHitStop > 0f) { sHitStop -= Time.unscaledDeltaTime; Time.timeScale = 0.06f; }
            else Time.timeScale = 1f;
            if (DEBUG) DebugKeys();
            TickPlay(dt);
        }

        void DebugKeys()
        {
            for (int i = 0; i < 5; i++)
                if (Inp.Down(K.N1 + i)) StartChapter(i, true);
            if (Inp.Down(K.O) && chaseMode && !trapDone) { trapDone = true; return; }
            if (Inp.Down(K.O))
            {
                var steps = J.L(J.Get(ch, "steps"));
                int si = StepIndex();
                if (si < steps.Count) SetFlag(J.GS(J.D(steps[si]), "flag"));
            }
        }

        void TickPlay(float dt)
        {
            bool frozen = ui == "note" || ui == "tape" || ui == "book";
            UpdateUI(dt);
            if (state == "play") BookTick();
            if (frozen) return;
            clock += dt;
            nightT += dt;
            msgT -= dt;
            subT -= dt;
            TickVoiceQ();
            shake = Mathf.Max(0f, shake - dt * 1.5f);
            SecDeskTick();                  // E at the security desk opens the six fixed feeds (SecurityCams.cs)
            bool camsHeld = (Inp.Held(K.C) || camsForce) && (player.battery > 0f || InOffice()) && !player.hidden;
            if (camsHeld && ui == "") ui = "cams";
            if (!camsHeld && ui == "cams") ui = "";
            if (Inp.Down(K.R))
            {
                if (ui == "vellum") CloseUI();
                else if (ui == "") TryOpenVellumWheel();
            }
            bool control = ui == "";
            player.Tick(dt, control);
            if (state == "play") SalLine("saldgs_12", 0.9f);   // QF4: "game start", once per run
            if (state == "play") { MechTick(dt); TickPowerLines(dt); Grand.TickStage(Flag("theater_gen"), dt); }

            if (state == "play") { Puzzles3D(dt); TapesTick(dt); }
            if (control && (Inp.Down(K.E) || (Inp.MouseDown(1) && ViewModel.Sel(ViewModel.Tool.Grapple)))) Interact();
            if (control && Inp.Down(K.Q)) ThrowLure();
            if (control && Inp.Down(K.M))
            {
                if (Flag("got_mask")) { if (!player.maskOn && player.maskTime < Player.MASK_MAX * 0.2f) Say("The mask filter is still clogged. Give it a moment.", 2f); else { player.maskOn = !player.maskOn; Say(player.maskOn ? "Mask ON - the pups think you're one of them. Most MXs too, if you don't run." : "Mask off.", 2.5f); } }
                else Say("You don't have a mask.", 1.5f);
            }
            if (ui == "cams" && !InOffice()) player.battery = Mathf.Max(0f, player.battery - 4f * dt);

            // squeaky floor
            var pt = MX.Tile(player.transform.position);
            squeakT -= dt;
            if (squeak.Contains(pt) && !player.sneaking && player.cc.velocity.sqrMagnitude > 0.5f && squeakT <= 0f)
            {
                squeakT = 0.6f;
                noiseRadius = 14f;
                Sfx.Play("creak", 0.9f, 1.6f);
                foreach (var e in enemies)
                    if (e != null && !MXsDormant && e.kind != "sudden" && MX.Flat(e.transform.position, player.transform.position) < 14f && e.state != "chase") { e.state = "chase"; e.target = player.transform.position; e.lost = 2.5f; }
            }
            trailT -= dt;
            if (trailT <= 0f) { trailT = 0.1f; trail.Add(player.transform.position); if (trail.Count > 120) trail.RemoveAt(0); }

            UpdateItems(dt);
            UpdateLures(dt);
            for (int i = 0; i < enemies.Count; i++)
            {
                if (state != "play") return;
                if (enemies[i] != null) enemies[i].Tick(dt);
            }
            if (state != "play") return;
            TickLockerTension(dt);
            UpdatePDoors(false);
            UpdateOffice(dt);
            RunEvents();
            if (state != "play") return;
            if (chaseMode) UpdateChase(dt);
            // the audio bed follows the room: factory hum in the plant, the drone in the dark stretches
            MXAudio.Ambience(chaseMode ? "hum" : (level.blackout ? "drone" : "factory"));
            // SESSION QF2: the vent - a hatch clunks open as you duck in, the scrape loops while you
            // crawl, and it closes behind you
            bool inVent = level.IsVent(MX.Tile(player.transform.position));
            if (inVent != wasInVent) { MXAudio.Vent(inVent, inVent); wasInVent = inVent; }
            else if (inVent) MXAudio.Vent(true, false);
            MXAudio.Tick(dt, player.transform.position);
            MXVoice.Tick(dt);
            UpdateAtmosphere(dt);
            UpdateWarnings();
            bannerT = Mathf.Max(0f, bannerT - dt);
            allasCallT = Mathf.Max(0f, allasCallT - dt);
            CheckExit(dt);
            TickPeek(dt);
        }

        void UpdateAtmosphere(float dt)
        {
            // Exceller darkens everything as it gets closer; blackouts kill the lamps
            float want = 0f;
            bool exChasing = false;
            float prox = 0f;
            foreach (var e in enemies)
            {
                if (e == null || e.stun > 0f || e.sleeping || MXsDormant) continue;
                float d = e.Dist();
                if (e.kind == "exceller")
                {
                    float k = 1f - d / 23f;
                    if (k > want) { want = k; exChasing = e.state == "chase"; }
                }
                if (e.kind != "sudden") prox = Mathf.Max(prox, 1f - d / 13f);
            }
            dread = Mathf.MoveTowards(dread, Mathf.Clamp01(want), dt * 0.8f);
            player.fear = Mathf.MoveTowards(player.fear, exChasing ? 100f * dread : 0f, dt * (exChasing ? 25f : 12f));
            blackoutT -= dt;
            level.blackout = blackoutT > 0f;
            // the factory is lit and readable; it only goes really dark when the story needs it
            // (Omega 090's chase through the vents, blackouts)
            bool needDark = chaseMode || level.blackout;
            darkness = Mathf.MoveTowards(darkness, needDark ? 1f : 0f, dt * (needDark ? 1.5f : 0.6f));
            bool lightsOn = J.Has(ch, "lights_on");
            Color amb = lightsOn ? new Color(0.46f, 0.45f, 0.46f) : new Color(0.36f, 0.35f, 0.38f);
            // every wing has its own coloured haze, so you always know where you are
            Color tintWant = AreaTint(AreaDressing.AreaAt(MX.Tile(player.transform.position)));
            fogTint = Color.Lerp(fogTint, tintWant, dt * 1.5f);
            RenderSettings.ambientLight = Color.Lerp(amb * brightness + fogTint * 0.6f, new Color(0.03f, 0.03f, 0.045f), darkness);
            RenderSettings.fogColor = Color.Lerp(fogTint, new Color(0.005f, 0.005f, 0.01f), darkness);
            RenderSettings.fogDensity = Mathf.Lerp(lightsOn ? 0.006f : 0.009f, 0.05f, darkness);
            if (ePhase == "ride")
            {
                // on the MX Express the show lighting wins over the chase darkness: a purple blacklight wash, almost no fog
                RenderSettings.ambientLight = new Color(0.32f, 0.24f, 0.42f) * brightness;
                RenderSettings.fogColor = new Color(0.05f, 0.02f, 0.08f);
                RenderSettings.fogDensity = 0.004f;
            }
            level.lampMul = (1f - dread * 0.6f) * (lightsOn ? 1.7f : 1.45f) * Mathf.Lerp(1f, 0.3f, darkness);
            if (vignette != null) vignette.intensity.Override(0.3f + dread * 0.45f + darkness * 0.2f + (player.hidden ? 0.25f : 0f));
            if (colorAdj != null) colorAdj.postExposure.Override(1.25f + (brightness - 1f) * 0.9f - dread * 1.0f - darkness * 0.9f);
            Sfx.Heart(prox);
        }

        static Color AreaTint(string a)
        {
            switch (a)
            {
                case "production": return new Color(0.05f, 0.09f, 0.11f);   // cold factory blue
                case "greenhouse": case "greendome": return new Color(0.05f, 0.14f, 0.07f);   // sickly green
                case "daycare": return new Color(0.09f, 0.05f, 0.11f);      // purple
                case "playwing": return new Color(0.1f, 0.04f, 0.08f);      // pink-magenta
                case "kitchen": return new Color(0.1f, 0.05f, 0.03f);       // warm red
                case "theater": return new Color(0.1f, 0.03f, 0.05f);       // deep red
                case "hall": return new Color(0.09f, 0.07f, 0.03f);         // gold
                case "classrooms": return new Color(0.04f, 0.08f, 0.08f);   // teal
                case "express": return new Color(0.04f, 0.05f, 0.11f);      // blue
                case "plaza": return new Color(0.07f, 0.04f, 0.1f);         // violet
                case "innovation": return new Color(0.03f, 0.09f, 0.08f);   // lab green-cyan
                case "storage": return new Color(0.08f, 0.07f, 0.05f);      // dusty amber
                case "entrance": return new Color(0.08f, 0.05f, 0.09f);        // Life Co. purple
            }
            return new Color(0.04f, 0.04f, 0.05f);
        }

        void CheckExit(float dt)
        {
            exitMsgT -= dt;
            if (exitLift != null) { TickLift(dt); return; }
            if (J.Has(ch, "auto") && ExitOk()) { FinishPart(); return; }
            if (player == null || !J.Has(ch, "exit")) return;
            if (MX.Flat(player.transform.position, MX.W(J.T(ch["exit"]))) > 1.8f) return;
            if (ExitOk())
            {
                Sfx.Play("chime", 1f);
                FinishPart();
            }
            else if (exitMsgT <= 0f)
            {
                exitMsgT = 3f;
                Say(chaseMode ? "Hold E at the lobby shutter lever first!" : J.GS(ch, "exit_locked", "The exit is locked."), 3f);
            }
        }

        bool ExitOk()
        {
            string need = J.GS(ch, "exit_need");
            if (need != "" && !Flag(need)) return false;
            if (J.Has(ch, "chase_cfg") && chaseMode && !trapDone) return false;
            return true;
        }

        public bool InSteam()
        {
            var t = MX.Tile(player.transform.position);
            foreach (var sv in level.steams)
                if (MX.Tile(sv.transform.position) == t && sv.Active()) return true;
            return false;
        }

        public Vector3? TrailPoint(float secondsAgo)
        {
            int back = Mathf.RoundToInt(secondsAgo / 0.1f);
            if (trail.Count <= back) return null;
            return trail[trail.Count - 1 - back];
        }

        // ---------------------------------------------------------------- death and checkpoints
        GameObject scare;
        [System.NonSerialized] public Jumpscare js;
        [System.NonSerialized] public FnafScare fnaf;   // the FNAF 2 Reimagined-style scare (preferred)
        float deadT;
        public string deathKind = "", deathWhy = "";

        // sludge, falls and the ending's shaft keep their own death screen; every MX uses the jumpscare
        public static bool JumpscareDeath(string kind, string why)
        {
            if (string.IsNullOrEmpty(kind) || kind == "allas" || kind == "sludge") return false;
            if (string.IsNullOrEmpty(why)) return true;
            string w = why.ToLowerInvariant();
            if (w.Contains("fell") || w.Contains("fall") || w.Contains("sludge") || w.Contains("shaft")) return false;
            return true;
        }

        public void Die(string kind, string why)
        {
            if (animTest) { if (state == "play") Debug.Log("PLAYTEST would have DIED: " + kind + " " + why); return; }
            if (state != "play" || DEBUG && Inp.Held(K.L)) return;
            state = "dead";
            deadT = 0f;
            deathKind = kind;
            deathWhy = string.IsNullOrEmpty(why) ? "Caught by " + MXData.Name(kind) + "." : why;
            // QF4: the recorded voice beats - the MX's own death line, and Saldgs on the way down
            MXVoice.DeathLine(kind);
            string dl = deathWhy.ToLowerInvariant();
            if (dl.Contains("fall") || dl.Contains("fell") || dl.Contains("shaft") || dl.Contains("sludge"))
                SalLine("saldgs_16", 0.95f);
            ui = "";
            // FNAF 2 style: falls and the sludge keep the old screen, every MX gets the shared jumpscare
            if (JumpscareDeath(kind, why))
            {
                Enemy who = null; float best = 1e9f;
                foreach (var e in enemies)
                {
                    if (e == null || e.kind != kind) continue;
                    float d = MX.Flat(e.transform.position, player.transform.position);
                    if (d < best) { best = d; who = e; }
                }
                if (who != null) player.SnapLook(who.transform.position + Vector3.up * 1.5f);
                else player.SnapLook(player.transform.position + player.transform.forward * 2f + Vector3.up * 1.5f);
                fnaf = FnafScare.Play(kind, player);
                if (fnaf != null) return;
                js = Jumpscare.Play(kind, player, who != null ? who.transform.position : player.transform.position);
                if (js != null) return;
            }
            // jumpscare: the MX right in your face
            scare = new GameObject("Jumpscare");
            scare.transform.SetParent(player.cam.transform, false);
            float sheetH = OmegaRig.SheetName(kind) != null ? OmegaRig.SheetHeight(kind, 3.4f) : 0f;   // the sheet-built MXs: face lands in view
            scare.transform.localPosition = sheetH > 0f ? new Vector3(0, -sheetH * 0.88f, sheetH * 0.42f) :
                new Vector3(0, kind == "pup" ? -0.75f : (kind == "exceller" ? -2.75f : (kind == "omega" ? -3.65f : (kind == "aagar" ? -2.95f : (kind == "kabob" ? -2.3f : (kind == "teacher" || kind == "snicker" ? -3.3f : -2.05f))))), kind == "pup" ? 0.75f : (kind == "omega" ? 1.65f : (kind == "aagar" ? 1.4f : (kind == "kabob" ? 1.2f : (kind == "teacher" || kind == "snicker" ? 1.5f : 1.05f)))));
            scare.transform.localRotation = Quaternion.Euler(0, 180, 0);
            MXModel.Build(kind, scare.transform, 1f, null);
            // SESSION QF: the Mixamo mesh is what the player sees in the scare and in the kill cutscene
            // that follows it; the old rig stays built underneath because the choreography poses it.
            var scareRigQf = scare.GetComponentInChildren<OmegaRig>();
            var scareBodyQf = MXM2View.Scare(kind, scare.transform, scareRigQf, 1f);
            if (scareBodyQf != null)
            {
                var sAnimQf = scareBodyQf.GetComponentInChildren<Animator>();
                if (sAnimQf != null) sAnimQf.CrossFade("Scream", 0.1f, 0, 0f);
            }
            var l = scare.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 4f;
            l.intensity = 3f;
            l.color = MXModel.EyeColor(kind);
            MX.SetLayer(scare, 2);
            if (KillBegin(kind)) return;
            // cinematic set-up first: stillness, then the snap (ScareDirector.cs), then the fight
            BeginScare(kind);
            if (!sIntro) StruggleStart(kind);
        }

        Dictionary<string, object> SaveCheckpoint()
        {
            var cp = new Dictionary<string, object>();
            cp["flags"] = new Dictionary<string, bool>(flags);
            cp["cards"] = new List<string>(cards);
            cp["parts"] = new List<string>(parts);
            cp["toys"] = toys; cp["bone"] = bone; cp["fuses"] = fuses; cp["tapes"] = tapes;
            cp["cells"] = cells; cp["mtapes"] = new List<int>(carriedTapes); cp["bank"] = new Dictionary<string, int>(bankFill);
            cp["tools"] = new[] { player.hasLaserTool, player.hasGrapple, player.hasMagnet };
            cp["clock"] = clock;
            cp["battery"] = player.battery;
            cp["mask"] = player.maskOn;
            cp["chase"] = chaseMode;
            cp["pos"] = player.transform.position;
            var extra = new List<SavedItem>();
            foreach (var it in items)
            {
                if (it.taken || !it.spawned) continue;
                extra.Add(new SavedItem { type = it.type, id = it.id, pos = it.pos, key = it.key });
            }
            cp["extra"] = extra;
            return cp;
        }

        public void RestartDebug() { RestartFromCheckpoint(); }

        void RestartFromCheckpoint()
        {
            var cp = checkpoint;
            if (scare != null) { StruggleEnd(); Destroy(scare); scare = null; }
            StartChapter(chapter, false);
            if (cp == null) return;
            // StartChapter() has already restored every run-wide flag. Only the per-chapter event
            // flags need replaying from the checkpoint so an event does not fire twice.
            foreach (var kv in (Dictionary<string, bool>)cp["flags"])
                if (kv.Value && kv.Key.StartsWith("_ev")) flags[kv.Key] = true;
            // Inventory is deliberately NOT rolled back: an item in your hands when you die stays
            // in your hands, and a solved puzzle stays solved. Checkpoints only rewind position/time.
            clock = (float)cp["clock"];
            player.battery = Mathf.Max(40f, (float)cp["battery"]);
            foreach (var e in enemies) if (e != null) e.grace = 6f;   // respawning: nobody is waiting right on top of you
            player.maskOn = (bool)cp["mask"];
            foreach (var ex in (List<SavedItem>)cp["extra"])
            {
                var it = AddItem(ex.type, MX.Tile(ex.pos), true, ex.id, ex.key);
                it.pos = ex.pos;
            }
            for (int i = 0; i < events.Count; i++)
            {
                if (!Flag("_ev" + i)) continue;
                var ev = events[i];
                ev["done"] = true;
                string d = J.GS(ev, "do");
                if (d == "spawn" || d == "hunt") FireEvent(ev);
            }
            UpdatePDoors(true);
            player.Teleport((Vector3)cp["pos"]);
            checkpoint = cp;
            if ((bool)cp["chase"]) BeginChase();
            else Say("Back to the last checkpoint.", 2.5f);
            if (Flag("omega_buried") && !Flag("finale_ready")) RebuildCeilingAfterRetry();
            if (Flag("finale_ready") && !Flag("finale_done")) StartFinale();
            if (Flag("ending_ready") && !Flag("finale_done")) StartEnding(endStage);
        }

        // ---------------------------------------------------------------- items
        Item AddItem(string type, Vector2Int tile, bool spawned, int id, string key = null)
        {
            itemUid++;
            if (string.IsNullOrEmpty(key))
                key = spawned ? "spawn:" + (++itemSpawnUid)
                              : "fixed:" + chapter + ":" + type + ":" + id + ":" + tile.x + "," + tile.y;
            var it = new Item { type = type, id = id, uid = itemUid, key = key, spawned = spawned, pos = MX.W(tile, 0.18f) };
            it.go = new GameObject("Item_" + type);
            it.go.transform.SetParent(chRoot, false);
            it.go.transform.position = it.pos;
            Color c = new Color(0.9f, 0.9f, 0.9f);
            if (type.StartsWith("card_")) c = CardCol(type.Substring(5));
            else if (type == "exitkey") c = new Color(1f, 0.82f, 0.2f);       // gold
            else if (type == "part_battery") c = new Color(1f, 0.5f, 0.15f);  // orange power cell
            else if (type == "mask" || type == "part_head" || type == "part_body") c = new Color(0.72f, 0.48f, 1f);
            else c = new Color(0, 0, 0, 0);                                   // keep the asset's own colours
            // SESSION QF2: the owner's real models first; the old primitives only when a file is missing.
            // the cells and the utility rig are built here (no usable downloaded asset): glowing canister, and one rig with all three tools
            GameObject real = null; bool custom = false;
            if (type == "cell") { CollectModels.Cell(it.go.transform, new Color(0.3f, 0.9f, 1f)); custom = true; }
            else if (type == "part_battery") { CollectModels.Cell(it.go.transform, new Color(1f, 0.55f, 0.15f)); custom = true; }
            else if (type == "hands" || type == "laser" || type == "grapple") { CollectModels.Rig(it.go.transform); custom = true; }
            else if (type.StartsWith("card_")) { KeycardModel(it.go.transform, c); it.go.transform.position += Vector3.up * 0.25f; custom = true; }
            else if (type == "fuse") { CollectModels.Fuse(it.go.transform); custom = true; }
            else if (type == "battery") { CollectModels.Battery(it.go.transform); custom = true; }
            else if (type == "cassette") { CollectModels.Cassette(it.go.transform); MX.Text(it.go.transform, new Vector3(0, 0.07f, 0.02f), "VHS " + id, new Color(0.8f, 0.1f, 0.15f), 0.010f).transform.localRotation = Quaternion.Euler(90, 0, 0); custom = true; }
            else real = MXItems.Build(type, it.go.transform, c);
            if (real != null && type == "hands")
            {
                var l2 = MXItems.Build("laser", it.go.transform, c); if (l2 != null) l2.transform.localPosition += new Vector3(-0.28f, 0, 0);
                var g2 = MXItems.Build("grapple", it.go.transform, c); if (g2 != null) g2.transform.localPosition += new Vector3(0.28f, 0, 0);
            }
            if (real != null && type == "cassette")
                MX.Text(it.go.transform, new Vector3(0, 0.11f, 0), "VHS " + id, new Color(0.8f, 0.1f, 0.15f), 0.010f).transform.localRotation = Quaternion.Euler(90, 0, 0);
            if (real == null && !custom)
            switch (type)
            {
                case "toy": MX.Prim(PrimitiveType.Sphere, it.go.transform, Vector3.zero, Vector3.one * 0.35f, MX.Mat(new Color(1f, 0.85f, 0.2f), 0.6f, 0.5f)); break;
                case "battery": MX.Prim(PrimitiveType.Cylinder, it.go.transform, Vector3.zero, new Vector3(0.15f, 0.18f, 0.15f), MX.Mat(new Color(1f, 0.85f, 0.15f), 0.5f, 1.2f)); break;
                case "tape": BuildTapeTV(it, tile); break;   // tapes play on a TV cart (see Tapes3D.cs)
                case "cassette":
                    MX.Prim(PrimitiveType.Cube, it.go.transform, Vector3.zero, new Vector3(0.38f, 0.06f, 0.22f), MX.Mat(new Color(0.06f, 0.06f, 0.07f), 0.6f));
                    MX.Prim(PrimitiveType.Cube, it.go.transform, new Vector3(0, 0.032f, 0), new Vector3(0.28f, 0.005f, 0.12f), MX.Mat(new Color(0.95f, 0.92f, 0.85f), 0.3f, 0.5f));
                    MX.Text(it.go.transform, new Vector3(0, 0.04f, 0), "VHS " + id, new Color(0.8f, 0.1f, 0.15f), 0.012f).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "cell":
                    MX.Prim(PrimitiveType.Cylinder, it.go.transform, Vector3.zero, new Vector3(0.22f, 0.3f, 0.22f), MX.Mat(new Color(0.3f, 0.9f, 1f), 0.5f, 2.2f));
                    MX.Prim(PrimitiveType.Cylinder, it.go.transform, new Vector3(0, 0.33f, 0), new Vector3(0.12f, 0.04f, 0.12f), MX.Mat(new Color(0.6f, 0.62f, 0.66f), 0.7f, 0f, 0.9f));
                    break;
                case "laser":
                    MX.Prim(PrimitiveType.Cube, it.go.transform, Vector3.zero, new Vector3(0.12f, 0.16f, 0.5f), MX.Mat(new Color(0.25f, 0.25f, 0.28f), 0.6f, 0f, 0.8f));
                    MX.Prim(PrimitiveType.Cylinder, it.go.transform, new Vector3(0, 0.03f, 0.3f), new Vector3(0.06f, 0.08f, 0.06f), MX.Mat(new Color(1f, 0.2f, 0.15f), 0.5f, 2.5f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "hands":
                    foreach (float hx in new[] { -0.14f, 0.14f })
                    {
                        MX.Prim(PrimitiveType.Sphere, it.go.transform, new Vector3(hx, 0, 0), new Vector3(0.2f, 0.12f, 0.26f), MX.Mat(new Color(0.2f, 0.45f, 0.95f), 0.5f, 0.8f));
                        MX.Prim(PrimitiveType.Cylinder, it.go.transform, new Vector3(hx, 0, -0.2f), new Vector3(0.1f, 0.12f, 0.1f), MX.Mat(new Color(0.6f, 0.62f, 0.66f), 0.7f, 0f, 0.9f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                    break;
                case "grapple":
                    MX.Prim(PrimitiveType.Cylinder, it.go.transform, Vector3.zero, new Vector3(0.18f, 0.2f, 0.18f), MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.5f, 0.6f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    for (int i = 0; i < 3; i++) MX.Prim(PrimitiveType.Cube, it.go.transform, new Vector3(0, 0, 0.2f), new Vector3(0.04f, 0.04f, 0.3f), MX.Mat(new Color(0.6f, 0.62f, 0.66f), 0.7f, 0f, 0.9f)).transform.localRotation = Quaternion.Euler(0, -30 + i * 30, 0);
                    break;
                case "fuse": MX.Prim(PrimitiveType.Cylinder, it.go.transform, Vector3.zero, new Vector3(0.14f, 0.2f, 0.14f), MX.Mat(new Color(1f, 0.25f, 0.15f), 0.6f, 1f)); break;
                case "mask": CollectModels.Mask(it.go.transform); break;
                case "part_head": CollectModels.Head(it.go.transform); break;
                case "part_body": CollectModels.Body(it.go.transform); break;
                case "exitkey": MX.Prim(PrimitiveType.Cube, it.go.transform, Vector3.zero, new Vector3(0.5f, 0.1f, 0.15f), MX.Mat(new Color(1f, 0.8f, 0.2f), 0.9f, 1.5f, 1f)); break;
                case "doc": MX.Prim(PrimitiveType.Cube, it.go.transform, Vector3.zero, new Vector3(0.3f, 0.02f, 0.4f), MX.Mat(new Color(0.95f, 0.92f, 0.8f), 0.1f, 0.6f)); break;
                case "bone": CollectModels.Bone(it.go.transform); break;
                default:
                    if (type.StartsWith("card_")) KeycardModel(it.go.transform, c);
                    else MX.Prim(PrimitiveType.Cylinder, it.go.transform, Vector3.zero, new Vector3(0.3f, 0.06f, 0.3f), MX.Mat(new Color(0.6f, 0.62f, 0.66f), 0.7f, 0.4f, 0.9f)); // parts: gears
                    break;
            }
            // SESSION QF2: the floor ring is a hint, not a spotlight - small, faint and item-coloured
            Color ringC = type.StartsWith("card_") ? CardCol(type.Substring(5)) : new Color(1f, 0.85f, 0.3f);
            it.ring = MX.Prim(PrimitiveType.Cylinder, chRoot, new Vector3(it.pos.x, 0.01f, it.pos.z), new Vector3(0.34f, 0.004f, 0.34f), MX.Mat(ringC, 0.2f, 0.22f));
            if (type == "tape") it.ring.SetActive(false);
            MX.SetLayer(it.go, 2);
            if (collectedItems.Contains(key))
            {
                it.taken = true;
                it.go.SetActive(false);
                if (it.ring != null) it.ring.SetActive(false);
            }
            items.Add(it);
            return it;
        }

        public static Color CardCol(string c)
        {
            switch (c)
            {
                case "red": return new Color(0.9f, 0.15f, 0.15f);
                case "green": return new Color(0.2f, 0.85f, 0.3f);
                case "yellow": return new Color(1f, 0.85f, 0.15f);
                case "blue": return new Color(0.25f, 0.5f, 1f);
            }
            return Color.white;
        }

        void UpdateItems(float dt)
        {
            var cam = player.cam.transform;
            foreach (var it in items)
            {
                if (it.taken || it.go == null || it.type == "tape") continue;
                // SESSION QF2: a slow 30 deg/s spin and a gentle bob, so a real model reads as a pickup
                float bob = Mathf.Sin(Time.time * 1.7f + it.id) * 0.035f;
                it.go.transform.position = it.pos + Vector3.up * bob;
                it.go.transform.Rotate(0, 30f * dt, 0);
                if (it.ring != null && !it.raised) it.ring.transform.position = new Vector3(it.pos.x, 0.01f, it.pos.z);
                Vector3 d = it.pos - player.transform.position;
                d.y = 0;
                // magnet hands pull items in
                if (player.magnet && !it.raised && d.magnitude < 10f && Vector3.Angle(cam.forward, it.pos - cam.position) < 30f)
                    it.pos = Vector3.MoveTowards(it.pos, player.transform.position + Vector3.up * 1f, dt * 9f);
                bool pulled = player.magnet && !it.raised && d.magnitude < 1.2f;   // the magnet hand hauls it into your palm
                bool reach = d.magnitude < 2.0f && (!it.raised || player.transform.position.y > it.pos.y - 1.3f);
                if (it.type == "laser" || it.type == "grapple") { it.taken = true; it.go.SetActive(false); if (it.ring != null) it.ring.SetActive(false); continue; }   // one utility rig, not three parts
                if (reach && state == "play" && ui == "") { if (d.magnitude < 1.5f) Say("E - pick up", 0.3f); if (Inp.Down(K.E) || pulled) { TakeItem(it); } }
            }
        }

        void TakeItem(Item it)
        {
            it.taken = true;
            collectedItems.Add(it.key);
            it.go.SetActive(false);
            if (it.ring != null) it.ring.SetActive(false);
            string tp = it.type;
            Sfx.Play("chime", 0.5f, 1.4f);
            if (tp == "doc")
            {
                docsGot++;
                var dd = J.L(J.Get(J.D(MXData.Story["DOCS"]), it.id.ToString()));
                OpenUI("note");
                noteTitle = (dd.Count > 0 ? J.S(dd[0]) : "Document") + "  (" + docsGot + "/" + docsNeed + ")";
                noteText = dd.Count > 1 ? J.S(dd[1]) : "";
                Sfx.Play("paper", 0.8f);
                if (docsGot >= docsNeed) SetFlag("docs_done");
                return;
            }
            if (tp.StartsWith("card_"))
            {
                string col = tp.Substring(5);
                cards.Add(col);
                Say(col.ToUpper() + " keycard! Use it on a " + col + " door (E).", 3.5f);
                if (col == "red") AllasLine(4);
                SetFlag(tp);
            }
            else if (tp.StartsWith("part_"))
            {
                string nm = tp.Substring(5);
                parts.Add(nm);
                Say("Picked up: " + PartName(nm), 2.5f);
                foreach (var p in puzzles)
                    if (p.type == "assembler")
                    {
                        bool all = true;
                        foreach (var n in J.L(J.Get(p.d, "needs"))) if (!parts.Contains(J.S(n))) all = false;
                        if (all) SetFlag("parts_" + p.id);
                    }
            }
            else if (tp == "toy") { toys++; Say("Squeaky toy. Press Q to throw it and lure MXs away.", 3f); }
            else if (tp == "bone") { bone = true; Say("Got the Squeaky Bone back.", 2f); }
            else if (tp == "mask") { SetFlag("got_mask"); Say("An MX mask! Press M to put it on.", 3.5f); AllasLine(5); }
            else if (tp == "fuse") { fuses++; Say("Fuse (" + fuses + ")", 2.5f); }
            else if (tp == "cell") { cells++; Say("Power cell (" + cells + "). Slot it into a cell bank.", 2.5f); }
            else if (tp == "cassette") { carriedTapes.Add(it.id); Sfx.Play("tape", 0.6f); Say("VHS tape #" + it.id + ". Find VHS station #" + it.id + " and press E to play it.", 3.5f); }
                        else if (tp == "hands") { player.hasMagnet = player.hasGrapple = player.hasLaserTool = true; SetFlag("got_hands"); SetFlag("got_grapple"); SetFlag("got_laser"); Say("UTILITY RIG: 1 Magnetic hand (hold right click), 2 Grappling hook (right click a yellow hook), 3 Laser cutter (right click to stun).", 7f); }
                        else if (tp == "exitkey") { SetFlag("got_exitkey"); Say("The master key!", 2.5f); }
            else if (tp == "tape")
            {
                tapes++;
                tapeId = it.id;
                ui = "tape";
                Sfx.Play("tape", 0.8f);
            }
            else { player.battery = Mathf.Min(100f, player.battery + 50f); player.laserShots = Player.LASER_MAX; Say("Battery +50 - laser reloaded", 1.8f); }
        }

        public static string PartName(string n) { return MX.PART_NAMES.ContainsKey(n) ? MX.PART_NAMES[n] : n; }

        // ---------------------------------------------------------------- lures (thrown toys)
        void ThrowLure()
        {
            string kind;
            if (bone) { kind = "bone"; bone = false; }
            else if (toys > 0) { kind = "toy"; toys--; }
            else { Say("Nothing to throw. Find squeaky toys.", 2f); return; }
            var cam = player.cam.transform;
            float dist = 12f;
            RaycastHit hit;
            if (Physics.Raycast(cam.position, cam.forward, out hit, 12f, ~(1 << 2), QueryTriggerInteraction.Ignore)) dist = Mathf.Max(0.5f, hit.distance - 0.4f);
            Vector3 land = cam.position + cam.forward * dist;
            land.y = 0.2f;
            var l = new Lure { pos = land, from = cam.position, fly = 0.4f, t = kind == "bone" ? 6f : 4.5f, r = kind == "bone" ? 29f : 18f, kind = kind };
            l.go = MX.Prim(PrimitiveType.Sphere, chRoot, cam.position, Vector3.one * 0.3f, MX.Mat(kind == "bone" ? Color.white : new Color(1f, 0.85f, 0.2f), 0.5f, 0.8f));
            MX.SetLayer(l.go, 2);
            lures.Add(l);
            Sfx.Play("whoosh", 0.6f);
        }

        void UpdateLures(float dt)
        {
            for (int i = lures.Count - 1; i >= 0; i--)
            {
                var l = lures[i];
                if (l.fly > 0f)
                {
                    l.fly -= dt;
                    float k = 1f - Mathf.Clamp01(l.fly / 0.4f);
                    l.go.transform.position = Vector3.Lerp(l.from, l.pos, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
                    if (l.fly <= 0f) Sfx.At("creak", l.pos, 1f);
                    continue;
                }
                l.t -= dt;
                // the Squeaky Bone thrown near Exceller: the Pups pile onto him
                if (l.kind == "bone" && Flag("wires_done") && !Flag("exceller_down") && state == "play")
                {
                    Enemy exc = null;
                    foreach (var e in enemies) if (e != null && e.kind == "exceller") { exc = e; break; }
                    if (exc != null && MX.Flat(exc.transform.position, l.pos) < 9f)
                    {
                        cinExceller = exc; cinBone = l.pos;
                        Destroy(l.go); lures.RemoveAt(i);
                        PlayCinema("exceller_down", "play");
                        return;
                    }
                }
                // a bone that didn't land near him can be picked up again
                if (l.kind == "bone" && l.t - dt <= 0f && !Flag("exceller_down")) AddItem("bone", MX.Tile(l.pos), true, 0);
                if (Mathf.Repeat(l.t, 0.8f) < dt) Sfx.At("tone3", l.pos, 0.5f);
                if (l.t <= 0f) { Destroy(l.go); lures.RemoveAt(i); }
            }
        }

        public Lure LureFor(Enemy e)
        {
            if (e.kind == "echo" || e.kind == "sudden") return null;
            foreach (var l in lures)
            {
                if (l.fly > 0f) continue;
                if (MX.Flat(e.transform.position, l.pos) < l.r && (e.state != "chase" || l.kind == "bone" || e.lured)) return l;
            }
            return null;
        }

        // ---------------------------------------------------------------- puzzle doors
        void MakePDoor(Dictionary<string, object> d)
        {
            var pd = new PDoor { d = d, id = J.GS(d, "id"), open = true };
            foreach (var t in J.L(d["tiles"])) pd.tiles.Add(J.T(t));
            Vector3 mn = MX.W(pd.tiles[0]), mx = mn;
            foreach (var t in pd.tiles) { mn = Vector3.Min(mn, MX.W(t)); mx = Vector3.Max(mx, MX.W(t)); }
            Vector3 size = mx - mn + new Vector3(MX.S, 0, MX.S);
            // doors are thin across the passage
            bool alongX = size.x >= size.z;
            if (pd.tiles.Count == 1) alongX = !level.IsOpenFloor(pd.tiles[0] + Vector2Int.left) || !level.IsOpenFloor(pd.tiles[0] + Vector2Int.right);
            size = alongX ? new Vector3(size.x, 3.4f, 0.4f) : new Vector3(0.4f, 3.4f, size.z);
            string style = J.GS(d, "style", "lock");
            Color col = style == "power" ? new Color(0.95f, 0.75f, 0.1f) : style == "code" ? new Color(0.2f, 0.4f, 0.9f) : style == "lock" ? new Color(0.4f, 0.4f, 0.44f) : CardCol(style);
            pd.go = new GameObject("PDoor_" + pd.id);
            pd.go.transform.SetParent(chRoot, false);
            pd.go.transform.position = (mn + mx) * 0.5f;
            pd.go.transform.rotation = alongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0);
            float wdt = alongX ? size.x : size.z;
            var steel = MX.Mat(new Color(0.3f, 0.31f, 0.35f), 0.55f, 0f, 0.75f);
            var panel = new GameObject("panel");
            panel.transform.SetParent(pd.go.transform, false);
            panel.transform.localPosition = new Vector3(0, 1.7f, 0);
            var bc = panel.AddComponent<BoxCollider>(); bc.size = new Vector3(wdt, 3.4f, 0.4f);
            MX.Prim(PrimitiveType.Cube, panel.transform, Vector3.zero, new Vector3(wdt, 3.4f, 0.4f), steel);
            // the label: fixed on both faces of the frame header (not spinning)
            var lab = new GameObject("label").transform; lab.SetParent(pd.go.transform, false);
            MX.Text(lab, new Vector3(0, 3.48f, -0.27f), J.GS(d, "label", "LOCKED"), col, 0.03f);
            MX.Text(lab, new Vector3(0, 3.48f, 0.27f), J.GS(d, "label", "LOCKED"), col, 0.03f).transform.localRotation = Quaternion.Euler(0, 180, 0);
            // door face details (children of the sliding panel, both sides)
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f); var blk = MX.Mat(new Color(0.06f, 0.06f, 0.07f), 0.4f);
            var gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f); var lc = MX.Mat(col, 0.4f, 2f);
            var pt = panel.transform;
            System.Action<Vector3, Vector3, Material, float> part = (pos, sc, m, rz) =>
            {
                var g = MX.Prim(PrimitiveType.Cube, pd.go.transform, pos, sc, m);
                g.transform.localRotation = Quaternion.Euler(0, 0, rz);
                g.transform.SetParent(pt, true);
            };
            int ch = Mathf.Max(4, Mathf.RoundToInt(wdt / 0.45f));
            foreach (float f in new[] { -0.205f, 0.205f })
            {
                for (int i = 0; i < ch; i++) part(new Vector3(-wdt * 0.5f + (i + 0.5f) * wdt / ch, 0.35f, f), new Vector3(wdt / ch * 0.55f, 0.5f, 0.01f), i % 2 == 0 ? yel : blk, 35f);
                part(new Vector3(0, 0.66f, f), new Vector3(wdt, 0.06f, 0.012f), gold, 0f);
                part(new Vector3(0, 2.55f, f), new Vector3(wdt * 0.9f, 0.18f, 0.012f), lc, 0f);           // keycard-colour light strip
                part(new Vector3(0, 1.6f, f), new Vector3(Mathf.Min(1.2f, wdt * 0.6f), 0.7f, 0.012f), MX.Mat(new Color(0.36f, 0.08f, 0.55f), 0.45f), 0f);
                part(new Vector3(0, 1.6f, f * 1.02f), new Vector3(Mathf.Min(0.9f, wdt * 0.45f), 0.12f, 0.01f), gold, 0f);
                for (int i = 0; i < 6; i++) part(new Vector3(-wdt * 0.45f + i * wdt * 0.18f, 3.25f, f), new Vector3(0.06f, 0.06f, 0.015f), MX.Mat(new Color(0.55f, 0.56f, 0.6f), 0.7f, 0f, 1f), 45f);
            }
            // fixed frame: hazard posts, a header with warning lights and the keycard reader
            var frm = MX.Mat(new Color(0.15f, 0.15f, 0.17f), 0.45f, 0f, 0.7f);
            foreach (float sx in new[] { -1f, 1f })
            {
                MX.Prim(PrimitiveType.Cube, pd.go.transform, new Vector3(sx * (wdt * 0.5f + 0.1f), 1.75f, 0), new Vector3(0.2f, 3.5f, 0.5f), frm);
                for (int i = 0; i < 6; i++)
                    foreach (float f in new[] { -0.255f, 0.255f })
                        MX.Prim(PrimitiveType.Cube, pd.go.transform, new Vector3(sx * (wdt * 0.5f + 0.1f), 0.3f + i * 0.5f, f), new Vector3(0.21f, 0.18f, 0.01f), i % 2 == 0 ? yel : blk).transform.localRotation = Quaternion.Euler(0, 0, 35f);
                MX.Prim(PrimitiveType.Sphere, pd.go.transform, new Vector3(sx * (wdt * 0.5f - 0.15f), 3.48f, -0.27f), new Vector3(0.15f, 0.15f, 0.08f), lc);
                MX.Prim(PrimitiveType.Sphere, pd.go.transform, new Vector3(sx * (wdt * 0.5f - 0.15f), 3.48f, 0.27f), new Vector3(0.15f, 0.15f, 0.08f), lc);
            }
            MX.Prim(PrimitiveType.Cube, pd.go.transform, new Vector3(0, 3.48f, 0), new Vector3(wdt + 0.4f, 0.28f, 0.5f), frm);
            // close the gap above the door all the way to the ceiling, so you can't see into the next room over it
            float ceilH = level.Ceil(pd.tiles[0]);
            if (ceilH > 3.7f) MX.Prim(PrimitiveType.Cube, pd.go.transform, new Vector3(0, (3.62f + ceilH) * 0.5f, 0), new Vector3(wdt + 0.6f, ceilH - 3.62f, 0.55f), MX.Mat(new Color(0.32f, 0.31f, 0.33f), 0.2f));
            foreach (float f in new[] { -1f, 1f })
            {   // keycard reader on the right post
                MX.Prim(PrimitiveType.Cube, pd.go.transform, new Vector3(wdt * 0.5f + 0.1f, 1.25f, f * 0.29f), new Vector3(0.16f, 0.24f, 0.06f), blk);
                MX.Prim(PrimitiveType.Cube, pd.go.transform, new Vector3(wdt * 0.5f + 0.1f, 1.3f, f * 0.32f), new Vector3(0.1f, 0.04f, 0.01f), lc);
            }
            pdoors.Add(pd);
        }

        bool DoorShouldOpen(PDoor pd)
        {
            if (J.Has(pd.d, "card")) return Flag("door_" + pd.id);
            return Flag(J.GS(pd.d, "flag")) || Flag("door_" + pd.id);
        }

        void UpdatePDoors(bool instant)
        {
            foreach (var pd in pdoors)
            {
                bool o = DoorShouldOpen(pd);
                if (o != pd.open)
                {
                    pd.open = o;
                    if (o && !instant) { Sfx.At("slam", pd.go.transform.position, 1f); Shake(0.2f); }
                }
                foreach (var t in pd.tiles) level.dynBlock[t.x, t.y] = !pd.open || IsGateClosed(t);
                pd.anim = instant ? (pd.open ? 1f : 0f) : Mathf.MoveTowards(pd.anim, pd.open ? 1f : 0f, Time.deltaTime * 0.8f);
                var panel = pd.go.transform.GetChild(0);
                panel.localPosition = new Vector3(0, 1.7f + pd.anim * 3.3f, 0);   // the security door slides up into the frame
                panel.GetComponent<Collider>().enabled = pd.anim < 0.5f;
                panel.gameObject.SetActive(pd.anim < 0.99f);
                pd.go.transform.GetChild(1).gameObject.SetActive(pd.anim < 0.5f);   // the LOCKED label goes away once it opens
            }
        }

        bool IsGateClosed(Vector2Int t)
        {
            foreach (var lv in levers)
                if (lv.gates.Contains(t) && lv.gateGos.Count > 0 && lv.gateGos[0].activeSelf) return true;
            return false;
        }

        PDoor NearDoor()
        {
            foreach (var pd in pdoors)
            {
                if (pd.open) continue;
                foreach (var t in pd.tiles)
                    if (MX.Flat(player.transform.position, MX.W(t)) < 3f) return pd;
            }
            return null;
        }

        // ---------------------------------------------------------------- puzzles
        void MakePuzzle(Dictionary<string, object> d)
        {
            var p = new Puzzle { d = d, type = J.GS(d, "type"), id = J.GS(d, "id"), tile = J.T(d["tile"]) };
            p.go = new GameObject("Puzzle_" + p.id);
            p.go.transform.SetParent(chRoot, false);
            p.go.transform.position = MX.W(p.tile, J.GF(d, "y", 0f));   // "y": up on a platform
            var t = p.go.transform;
            Material metal = MX.Mat(new Color(0.3f, 0.31f, 0.35f), 0.5f, 0f, 0.8f);
            switch (p.type)
            {
                case "generator": case "cellbank": case "heavy": case "lever":
                    BuildMech(p, t);
                    break;
                case "secret":
                    {
                        // a hidden door in the wall: a plain wall panel until the valves are done, then a dark doorway with a green lamp
                        var fr = MX.Mat(new Color(0.25f, 0.26f, 0.28f), 0.5f, 0f, 0.7f);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.02f, 0.6f), new Vector3(2.2f, 0.04f, 0.6f), fr);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.5f, 0.92f), new Vector3(1.8f, 3f, 0.05f), MX.Mat(new Color(0.01f, 0.01f, 0.015f)));
                        foreach (float sx in new[] { -1f, 1f }) MX.Prim(PrimitiveType.Cube, t, new Vector3(sx, 1.55f, 0.85f), new Vector3(0.2f, 3.1f, 0.2f), fr);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 3.1f, 0.85f), new Vector3(2.2f, 0.2f, 0.2f), fr);
                        var slab = MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.5f, 0.82f), new Vector3(1.85f, 3f, 0.12f), MX.Mat(new Color(0.55f, 0.62f, 0.56f), 0.3f));
                        slab.name = "secret_slab";
                        p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0, 3.45f, 0.8f), Vector3.one * 0.22f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                    }
                    break;
                case "clue":
                    if (p.id.StartsWith("st_")) break;   // statue plaques: the statue itself is the clue
                    // SESSION QF11: the clue props were blank white boards until you pressed E. The
                    // poster-code puzzle needs its digits readable in the world, so the board now
                    // carries its own title and, where the JSON says so, a big painted digit.
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.7f, 0.16f), new Vector3(0.12f, 1.4f, 0.12f), metal);
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.55f, 0), new Vector3(0.98f, 1.25f, 0.05f), MX.Mat(new Color(0.95f, 0.9f, 0.75f), 0.1f, 0.3f));
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.55f, -0.03f), new Vector3(1.04f, 1.31f, 0.02f), MX.Mat(new Color(0.85f, 0.65f, 0.15f), 0.6f, 0f, 0.8f));
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.55f, -0.045f), new Vector3(0.93f, 1.2f, 0.01f), MX.Mat(new Color(0.95f, 0.9f, 0.75f), 0.1f, 0.3f));
                    string ctitle = J.GS(d, "title", "CLUE").Replace("\n", " ").Trim();
                    if (ctitle.Length > 28) ctitle = ctitle.Substring(0, 28);
                    var ct = MX.Text(t, new Vector3(0, 1.9f, -0.08f), ctitle.ToUpperInvariant(), new Color(0.16f, 0.08f, 0.24f), 0.0088f, 96);
                    ct.anchor = TextAnchor.UpperCenter;
                    // QF11: the body of the board was blank; the required puzzles need their clue
                    // in the world, not only in the press-E note. Wrap it to the board width.
                    string raw = J.GS(d, "text", "").Replace("\r", "").Trim();
                    int firstNl = raw.IndexOf('\n');
                    if (firstNl >= 0) raw = raw.Substring(firstNl + 1).Trim();
                    if (!J.Has(d, "digit") && raw.Length > 0)
                    {
                        var bodyLines = new List<string>();
                        foreach (string para in raw.Split('\n'))
                        {
                            string line = "";
                            foreach (string word in para.Split(' '))
                            {
                                if (word.Length == 0) continue;
                                string next = line.Length == 0 ? word : line + " " + word;
                                if (next.Length > 30) { if (line.Length > 0) bodyLines.Add(line); line = word; }
                                else line = next;
                            }
                            if (line.Length > 0) bodyLines.Add(line);
                        }
                        var cb = MX.Text(t, new Vector3(0, 1.66f, -0.08f), string.Join("\n", bodyLines.ToArray()), new Color(0.16f, 0.08f, 0.24f), 0.0054f, 96);
                        cb.anchor = TextAnchor.UpperCenter; cb.lineSpacing = 0.9f;
                    }
                    if (J.Has(d, "digit"))
                    {
                        MX.Text(t, new Vector3(0, 1.32f, -0.06f), J.GS(d, "digit"), new Color(0.16f, 0.08f, 0.24f), 0.26f, 96);
                    }
                    break;
                case "office_btn":
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.6f, 0), new Vector3(0.4f, 1.2f, 0.4f), metal);
                    p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.3f, 0), Vector3.one * 0.3f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                    break;
                case "purge":
                    MX.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.3f, 0), new Vector3(1.4f, 1.3f, 1.4f), MX.Mat(new Color(0.75f, 0.77f, 0.82f), 0.9f, 0.3f, 0.9f));
                    MX.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 2.7f, 0), new Vector3(0.3f, 0.2f, 0.3f), metal);
                    p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.3f, -0.75f), Vector3.one * 0.25f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                    break;
                case "assembler":
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1f, 0), new Vector3(1.8f, 2f, 1.4f), MX.Mat(new Color(0.55f, 0.35f, 0.6f), 0.4f));
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.3f, -0.71f), new Vector3(1.2f, 0.6f, 0.02f), MX.Mat(new Color(0.1f, 0.12f, 0.15f), 0.9f));
                    p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0, 2.15f, 0), Vector3.one * 0.25f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                    break;
                case "valve":
                    MX.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.5f, 0), new Vector3(0.15f, 0.5f, 0.15f), metal);
                    p.lamp = MX.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.05f, 0), new Vector3(0.7f, 0.04f, 0.7f), MX.Mat(new Color(0.85f, 0.15f, 0.15f), 0.5f)).GetComponent<Renderer>();
                    break;
                case "simon":
                    BuildSimon3D(p, t, metal);
                    break;
                case "lights":
                    BuildLights3D(p, t, metal);
                    break;
                case "simon_old":
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.3f, 0), new Vector3(1.4f, 1.4f, 0.2f), MX.Mat(new Color(0.15f, 0.15f, 0.18f)));
                    Color[] sc = { new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.8f, 0.3f), new Color(0.2f, 0.4f, 0.95f), new Color(1f, 0.85f, 0.2f) };
                    for (int i = 0; i < 4; i++)
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(-0.3f + (i % 2) * 0.6f, 1.6f - (i / 2) * 0.6f, -0.11f), new Vector3(0.5f, 0.5f, 0.02f), MX.Mat(sc[i], 0.5f, 0.6f));
                    MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.3f, 0), new Vector3(0.2f, 0.6f, 0.2f), metal);
                    p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0, 2.1f, 0), Vector3.one * 0.2f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                    break;
                default:
                    // socket, receiver, keypad, wires, fusebox: a wall-style panel on a post
                    if (p.type == "keypad") { BuildKeypad3D(p, t, metal); break; }
                    if (p.type == "fusebox" && Grand.Has("fusebox"))
                    {
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.02f, 0), new Vector3(0.6f, 0.04f, 0.5f), metal);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.7f, 0.12f), new Vector3(0.16f, 1.4f, 0.16f), metal);
                        Grand.FitBox("fusebox", t, new Vector3(0, 0.95f, 0f), Quaternion.Euler(0, Grand.BOX_TURN, 0), new Vector3(0.75f, 1.1f, 0.3f), true);
                        p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0, 2.2f, 0), Vector3.one * 0.15f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                        break;
                    }
                    {
                        Color pc = p.type == "socket" ? new Color(0.2f, 0.5f, 1f) : p.type == "keypad" ? new Color(0.2f, 0.9f, 0.4f) : p.type == "fusebox" ? new Color(1f, 0.8f, 0.1f) : p.type == "wires" ? new Color(1f, 0.5f, 0.1f) : new Color(0.7f, 0.7f, 0.75f);
                        // an industrial panel: base plate, post, a housing with hazard stripes, a glowing face, a caged lamp
                        var stripeY = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
                        var stripeK = MX.Mat(new Color(0.08f, 0.08f, 0.09f), 0.45f);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.02f, 0), new Vector3(0.55f, 0.04f, 0.55f), metal);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.55f, 0.03f), new Vector3(0.18f, 1.05f, 0.18f), metal);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.4f, 0), new Vector3(0.86f, 0.76f, 0.32f), metal);
                        for (int i = 0; i < 6; i++)
                            MX.Prim(PrimitiveType.Cube, t, new Vector3(-0.36f + i * 0.144f, 1.06f, -0.165f), new Vector3(0.144f, 0.07f, 0.01f), i % 2 == 0 ? stripeY : stripeK);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.45f, -0.165f), new Vector3(0.66f, 0.5f, 0.02f), MX.Mat(pc * 0.35f, 0.6f));
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.45f, -0.172f), new Vector3(0.56f, 0.4f, 0.01f), MX.Mat(pc, 0.6f, 1.2f));
                        foreach (float bx in new[] { -0.38f, 0.38f })
                            foreach (float by in new[] { 1.1f, 1.74f })
                                MX.Prim(PrimitiveType.Sphere, t, new Vector3(bx, by, -0.165f), Vector3.one * 0.035f, MX.Mat(new Color(0.7f, 0.7f, 0.68f), 0.7f, 0f, 1f));   // bolts
                        p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.92f, 0), Vector3.one * 0.15f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                        for (int i = 0; i < 3; i++)
                            MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.92f, 0), new Vector3(0.19f, 0.015f, 0.19f), metal).transform.localRotation = Quaternion.Euler(i * 60f, 0, 0);
                    }
                    break;
            }
            // face the puzzle toward the open side of the room
            Vector3 face = Vector3.back;
            foreach (var dd in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (level.IsWall(p.tile - dd) && level.IsOpenFloor(p.tile + dd)) { face = new Vector3(dd.x, 0, -dd.y); break; }
            p.go.transform.rotation = Quaternion.LookRotation(-face);
            // only real panel labels float: clue titles are whole sentences, and a billboard that big pushed through the walls
            string label = J.GS(d, "label", "");
            if (label != "" && !p.id.StartsWith("st_"))
            {
                var tm = MX.Text(t, new Vector3(0, 2.35f, 0), label, new Color(1f, 0.9f, 0.6f), 0.02f);
                tm.gameObject.AddComponent<Billboard>();
            }
            MX.SetLayer(p.go, 2);
            puzzles.Add(p);
        }

        // a keypad either unlocks a door (door_<door>) or throws a breaker flag
        bool PadDone(Dictionary<string, object> d) { return Flag("door_" + J.GS(d, "door")) || (J.Has(d, "flag") && Flag(J.GS(d, "flag"))); }

        bool PuzzleSolved(Puzzle p)
        {
            switch (p.type)
            {
                case "office_btn": return officeShut;
                case "socket": return player.handsCharge > 0f;
                case "keypad": return PadDone(p.d);
                case "valve": return GetValve(p.id) == J.GI(p.d, "target");
                case "clue": return false;
            }
            return Flag(J.GS(p.d, "flag"));
        }

        Puzzle NearestPuzzle()
        {
            Puzzle best = null;
            float bd = 1e9f;
            var cam = player.cam.transform;
            foreach (var p in puzzles)
            {
                float r = J.GF(p.d, "r", 72f) / 24f;   // 2D pixels -> metres
                if (J.Has(p.d, "y") && Mathf.Abs(player.transform.position.y - J.GF(p.d, "y", 0f)) > 1.5f) continue;   // up on a platform: you have to be up there too
                Vector3 c = MX.W(p.tile, 1.2f);
                float d = MX.Flat(player.transform.position, c);
                if (d > r) continue;
                float score = d + Vector3.Angle(cam.forward, c - cam.position) * 0.03f;
                if (score < bd) { bd = score; best = p; }
            }
            return best;
        }

        Locker NearestLocker()
        {
            Locker best = null;
            float bd = 2f;
            foreach (var lk in level.lockers)
            {
                float d = MX.Flat(player.transform.position, lk.transform.position);
                if (d < bd) { bd = d; best = lk; }
            }
            return best;
        }

        // the room door the crosshair is on (within arm's reach)
        public AutoDoor LookDoor()
        {
            var cam = player.cam.transform;
            AutoDoor best = null; float bd = 99f;
            foreach (var d in level.doors)
            {
                if (d == null || LockedByPDoor(d)) continue;   // a closed keycard/puzzle door takes the E press instead
                Vector3 to = d.transform.position + Vector3.up * 1.3f - cam.position;
                float dist = to.magnitude;
                if (dist > d.reach + 0.2f || dist > bd) continue;
                if (Vector3.Angle(cam.forward, to) > 40f) continue;
                best = d; bd = dist;
            }
            return best;
        }

        // a swing door that shares its doorway with a still-locked puzzle door
        public bool LockedByPDoor(AutoDoor d)
        {
            foreach (var pd in pdoors)
            {
                if (pd.open) continue;
                foreach (var t in pd.tiles)
                    if (MX.Flat(d.transform.position, MX.W(t)) < MX.S * 1.6f) return true;
            }
            return false;
        }

        public string PromptText()
        {
            if (player.hidden) return "E: leave the locker";
            if (ui == "crank") return "";
            if (aimHook != null) return "RIGHT CLICK: grapple";
            if (secDeskOpen) return "E / Esc: leave the cameras";
            if (ui == "" && NearSecDesk()) return "E: security cameras";
            TapeTV tst;
            if (TapeStationNear(out tst)) return "E: play VHS tape #" + tst.it.id;
            if (hoverPad != null)
            {
                if (hoverPad.p.type == "simon" && (simonP != hoverPad.p || simonPhase == "")) return Flag(J.GS(hoverPad.p.d, "flag")) ? "" : "E / Click: start MEMORY MATCH";
                if (hoverPad.p.type == "simon" && simonPhase != "input") return "Watch the lights...";
                return "E / Click: press " + hoverPad.label;
            }
            if (chaseMode && ceil != null && !ceil.done && MX.Flat(player.transform.position, MX.W(ceil.jack)) < 2.7f) return "HOLD E: release the ceiling supports";
            if (chaseMode)
                foreach (var lv in levers)
                    if (!lv.done && MX.Flat(player.transform.position, MX.W(lv.tile)) < 2.7f) return lv.final ? "HOLD E: slam the shutter!" : "HOLD E: pull the lever";
            var p = NearestPuzzle();
            if (p != null)
            {
                switch (p.type)
                {
                    case "socket": return ViewModel.Need(ViewModel.Tool.Magnet, "E: charge your hands + laser");
                    case "receiver": return Flag(J.GS(p.d, "flag")) ? "" : ViewModel.Need(ViewModel.Tool.Magnet, "E: plug in power (" + J.GS(p.d, "label", "panel") + ")");
                    case "clue": return "E: read";
                    case "purge": return Flag(J.GS(p.d, "flag")) ? "" : "E: PURGE THE MXM TANK";
                    case "keypad": return PadDone(p.d) ? "" : "E: use keypad";
                    case "simon": return Flag(J.GS(p.d, "flag")) ? "" : "E: memory board";
                    case "lights": return Flag(J.GS(p.d, "flag")) ? "" : "E: stage-light cue board";
                    case "wires": return Flag(J.GS(p.d, "flag")) ? "" : "E: fix the wiring";
                    case "assembler": return Flag(J.GS(p.d, "flag")) ? "" : "E: " + J.GS(p.d, "label", "machine");
                    case "fusebox": return Flag(J.GS(p.d, "flag")) ? "" : "E: fuse box";
                    case "secret": return Flag(J.GS(p.d, "flag")) ? "E: go through the secret door" : "";
                    case "generator": case "cellbank": case "heavy": case "lever": return MechPrompt(p);
                    case "valve": return "E: turn the " + J.GS(p.d, "label") + " valve (now " + GetValve(p.id) + ")";
                    case "office_btn": return "E: " + (officeShut ? "open" : "shut") + " the office door (power " + Mathf.RoundToInt(officePower) + "%)";
                }
            }
            var dr = NearDoor();
            if (dr != null) return J.Has(dr.d, "card") && cards.Contains(J.GS(dr.d, "card")) ? "E: use the " + J.GS(dr.d, "card") + " keycard" : J.GS(dr.d, "label", "Locked");
            if (NearestLocker() != null) return "E: hide in the locker";
            return "";
        }

        void Interact()
        {
            TapeTV tst;
            if (!player.hidden && TapeStationNear(out tst)) { PlayTapeAt(tst); return; }
            if (player.hidden)
            {
                MXVoice.Breathe(false);   // QF4: out of the locker, the quiet breathing stops
                player.hidden = false;
                var lk = player.locker;
                player.locker = null;
                lk.Pulse();
                player.Teleport(lk.transform.position + lk.transform.forward * 1.1f);
                player.Face(lk.transform.forward);
                Sfx.Play("door", 0.6f);
                return;
            }
            if (hoverPad != null) { PressPad(hoverPad); return; }
            var ld = LookDoor();
            if (ld != null) { ld.Toggle(player.transform.position); return; }
            var p = NearestPuzzle();
            if (p != null) { UsePuzzle(p); return; }
            var dr = NearDoor();
            if (dr != null)
            {
                if (J.Has(dr.d, "card"))
                {
                    if (cards.Contains(J.GS(dr.d, "card"))) { Sfx.Play("chime", 0.8f); SetFlag("door_" + dr.id); Say("Keycard accepted.", 2f); }
                    else { Sfx.Play("buzz", 0.4f); Say(J.GS(dr.d, "label", "Locked"), 2.5f); }
                }
                else { Sfx.Play("buzz", 0.4f); Say(J.GS(dr.d, "label", "Locked"), 2.5f); }
                return;
            }
            var locker = NearestLocker();
            if (locker != null)
            {
                locker.Pulse();
                player.hidden = true;
                MXVoice.Breathe(true);    // QF4: shut inside, his breathing loop comes up
                player.locker = locker;
                player.Face(locker.transform.forward);
                Sfx.Play("door", 0.6f);
                foreach (var e in enemies)
                    if (e != null) e.sawEnter = e.state == "chase" && e.sawT < 1f;
            }
        }

        int GetValve(string id) { int v; return valves.TryGetValue(id, out v) ? v : 0; }
        readonly Dictionary<string, int> valves = new Dictionary<string, int>();

        void UsePuzzle(Puzzle p)
        {
            var d = p.d;
            string label = J.GS(d, "label", "Panel");
            if (J.Has(d, "need") && p.type != "socket" && p.type != "fusebox" && !Flag(J.GS(d, "need")))   // the fuse box's "need" is a fuse count, not a step
            {
                Say("Not yet. There's something else to do first.", 2f);
                Sfx.Play("buzz", 0.3f);
                return;
            }
            if (J.Has(d, "need2") && !Flag(J.GS(d, "need2")))
            {
                Say("Not yet. You're missing something from earlier - finish the other steps first.", 2.5f);
                Sfx.Play("buzz", 0.3f);
                return;
            }
            switch (p.type)
            {
                case "purge":
                    if (Flag(J.GS(d, "flag"))) { Say("The mxm tank is empty.", 1.5f); break; }
                    SetFlag(J.GS(d, "flag"));
                    Sfx.Play("whoosh", 1f, 0.5f);
                    Shake(0.5f);
                    foreach (var e in enemies) if (e != null && e.kind == "allas") Destroy(e.gameObject);
                    enemies.RemoveAll(x => x == null || x.kind == "allas");
                    if (!J.Has(ch, "finale_after_purge")) Speak("allas", "...Saldgs? I... I can see again. GO!");
                    break;
                case "office_btn":
                    if (officeShut) { SetOffice(false); Say("Door open.", 1.2f); }
                    else if (officePower <= 1f) { Say("No power for the door. Wait for it to recharge.", 2f); Sfx.Play("buzz", 0.4f); }
                    else { SetOffice(true); Say("Door shut. It drains the office power, so don't hide forever.", 2.5f); }
                    break;
                case "socket":
                    if (!player.hasMagnet) { Say("You need the MAGNETIC HANDS to carry power. They're on the employee bench in the lobby.", 3f); Sfx.Play("buzz", 0.4f); return; }
                    if (J.Has(d, "need") && !Flag(J.GS(d, "need"))) { Say("The socket is dead. Something else needs power first.", 2.5f); Sfx.Play("buzz", 0.4f); return; }
                    player.handsMax = J.GF(d, "charge", 12f);
                    player.handsCharge = player.handsMax;
                    player.laserShots = Player.LASER_MAX;     // the charge station tops the laser up too
                    Sfx.Play("zap", 0.8f);
                    Say("Hands charged, laser reloaded! Plug them into a dead panel before the charge fades.", 3.2f);
                    break;
                case "receiver":
                    if (Flag(J.GS(d, "flag"))) Say(label + ": powered.", 1.5f);
                    else if (player.handsCharge > 0f) { player.handsCharge = 0f; Sfx.Play("zap", 1f); Shake(0.3f); Say(label + " powered!", 2.5f); SetFlag(J.GS(d, "flag")); }
                    else { Say(label + ": no power. Bring a charge from a socket with your hands.", 3f); Sfx.Play("buzz", 0.4f); }
                    break;
                case "clue":
                    OpenUI("note");
                    noteTitle = J.GS(d, "title");
                    noteText = J.GS(d, "text");
                    Sfx.Play("paper", 0.6f);
                    if (J.Has(d, "flag")) SetFlag(J.GS(d, "flag"));
                    break;
                case "keypad":
                    if (PadDone(d)) Say("Unlocked.", 1.5f);
                    else Say("Look at a button and press E (or click), or type the code on your keyboard.", 3f);
                    break;
                case "simon":
                    if (Flag(J.GS(d, "flag"))) Say("The board shows a smiley face.", 1.5f);
                    else if (simonP != p) StartSimon(p);
                    break;
                case "lights":
                    if (Flag(J.GS(d, "flag"))) Say("The stage lights hold their cue.", 1.5f);
                    else Say("Press the four coloured lamps in the order on the cue sheet.", 3f);
                    break;
                case "wires":
                    if (Flag(J.GS(d, "flag"))) Say("The wiring hums. Power is flowing.", 1.5f);
                    else { OpenUI("wires"); uiPuzzle = p; WiresNew(J.GI(d, "n", 4)); }
                    break;
                case "assembler":
                    UseAssembler(p);
                    break;
                case "generator": case "cellbank": case "heavy": case "lever":
                    UseMech(p);
                    break;
                case "secret":
                    if (Flag(J.GS(d, "flag"))) { Sfx.Play("door", 1f, 0.7f); StartEnding(0); }
                    break;
                case "fusebox":
                    if (Flag(J.GS(d, "flag"))) Say("Fuse box: all good.", 1.5f);
                    else if (fuses >= J.GI(d, "need")) { Sfx.Play("zap", 1f); Shake(0.4f); Say("Fuses in. Power restored!", 3f); SetFlag(J.GS(d, "flag")); }
                    else Say("Fuse box: " + fuses + " of " + J.GI(d, "need") + " fuses. Find the rest.", 2.5f);
                    break;
                case "valve":
                    {
                        int v = GetValve(p.id) % 3 + 1;
                        valves[p.id] = v;
                        Sfx.Play("creak", 0.6f);
                        Say(label + " valve: " + v, 1.6f);
                        p.go.transform.GetChild(1).localRotation = Quaternion.Euler(0, v * 120f, 0);
                        CheckValves(J.GS(d, "group"));
                    }
                    break;
            }
        }

        void CheckValves(string group)
        {
            foreach (var p in puzzles)
                if (p.type == "valve" && J.GS(p.d, "group") == group && GetValve(p.id) != J.GI(p.d, "target")) return;
            if (!Flag(group)) { Sfx.Play("zap", 0.8f); SetFlag(group); }
        }

        void UseAssembler(Puzzle p)
        {
            var d = p.d;
            string label = J.GS(d, "label", "Machine");
            if (Flag(J.GS(d, "flag"))) { Say(label + ": already built.", 1.5f); return; }
            if (J.Has(d, "power") && !Flag(J.GS(d, "power"))) { Say(label + " has no power. Bring a charge to its plug.", 3f); Sfx.Play("buzz", 0.4f); return; }
            string missing = "";
            foreach (var n in J.L(J.Get(d, "needs")))
                if (!parts.Contains(J.S(n))) missing += (missing == "" ? "" : ", ") + PartName(J.S(n));
            if (missing != "") { Say(label + " needs: " + missing, 3.5f); Sfx.Play("buzz", 0.4f); return; }
            foreach (var n in J.L(J.Get(d, "needs"))) parts.Remove(J.S(n));
            Sfx.Play("zap", 1f);
            Shake(0.4f);
            string give = J.GS(d, "give");
            if (give == "bone") { bone = true; Say("Built the Squeaky Bone! Press Q to throw it.", 4f); }
            else if (give == "liftkey") Say("The Assembler spits out the Lift Key!", 4f);
            SetFlag(J.GS(d, "flag"));
        }

        void UpdatePuzzleLamps()
        {
            foreach (var p in puzzles)
            {
                if (p.type == "secret" && p.go != null)
                {
                    var sl = p.go.transform.Find("secret_slab");
                    if (sl != null) sl.gameObject.SetActive(!Flag(J.GS(p.d, "flag")));
                }
                if (p.lamp != null && p.type != "valve")
                    p.lamp.sharedMaterial = MX.Mat(PuzzleSolved(p) ? new Color(0.2f, 1f, 0.35f) : new Color(1f, 0.15f, 0.1f), 0.5f, 2f);
            }
        }

        // ---------------------------------------------------------------- Security Office
        public bool InOffice() { return MX.InRect(OFFICE_RECT, MX.Tile(player.transform.position)); }

        bool OfficeLockedByStory()
        {
            foreach (var pd in pdoors)
                if (pd.tiles.Contains(OFFICE_DOOR) && !pd.open) return true;
            return false;
        }

        void SetOffice(bool shut)
        {
            officeShut = shut;
            Sfx.At("slam", MX.W(OFFICE_DOOR), shut ? 1f : 0.5f);
            Shake(0.15f);
        }

        void UpdateOffice(float dt)
        {
            UpdatePuzzleLamps();
            bool storyLocked = OfficeLockedByStory();
            if (storyLocked) officeShut = false;
            // the shutter slams down fast and winds back up slowly
            officeDrop = Mathf.MoveTowards(officeDrop, officeShut ? 1f : 0f, dt * (officeShut ? 3.5f : 0.9f));
            if (officeShutter != null)
            {
                officeShutter.localPosition = new Vector3(0, 3.0f * (1f - officeDrop * officeDrop), 0);
                officeShutterCol.enabled = officeDrop > 0.4f;
            }
            var beacon = officeShut && Mathf.Repeat(Time.time * 2f, 1f) < 0.5f ? MX.Mat(new Color(1f, 0.15f, 0.1f), 0.5f, 3f) : MX.Mat(new Color(0.25f, 0.05f, 0.05f), 0.5f);
            foreach (var b in officeBeacons) if (b != null && b.sharedMaterial != beacon) b.sharedMaterial = beacon;
            if (level != null && level.dynBlock != null && level.InB(OFFICE_DOOR))
                level.dynBlock[OFFICE_DOOR.x, OFFICE_DOOR.y] = storyLocked || officeShut;
            if (storyLocked) { officeWarn = ""; return; }
            if (officeShut)
            {
                officePower = Mathf.Max(0f, officePower - 3.5f * dt);
                if (officePower <= 0f)
                {
                    SetOffice(false);
                    Sfx.Play("buzz", 1f);
                    Shake(0.4f);
                    Say("The office power died. The door slides open!", 3f);
                }
            }
            else officePower = Mathf.Min(100f, officePower + 1.6f * dt);
            officeWarn = "";
            if (!InOffice()) { officeVisitT = Mathf.Max(officeVisitT, 12f); return; }
            player.battery = Mathf.Min(100f, player.battery + 2.5f * dt);
            Vector3 doorC = MX.W(OFFICE_OUT);
            float nearest = 1e9f;
            foreach (var e in enemies)
            {
                if (e == null || e.kind == "sudden") continue;
                float dd = MX.Flat(e.transform.position, doorC);
                nearest = Mathf.Min(nearest, dd);
                if (dd < 1.8f && officeShut && e.state != "chase")
                {
                    officeKnockT -= dt;
                    if (officeKnockT <= 0f)
                    {
                        officeKnockT = 2.2f;
                        Sfx.At("knock", doorC, 1f);
                        Shake(0.25f);
                        Say("*BANG* *BANG* Something is at the office door.", 2f);
                        e.knocks++;
                        if (e.knocks >= 3) { e.knocks = 0; e.PickPatrol(); }
                    }
                }
            }
            if (nearest < 12f) officeWarn = "FOOTSTEPS OUTSIDE THE DOOR";
            else if (nearest < 24f) officeWarn = "Something is coming down the hall...";
            officeVisitT -= dt;
            if (officeVisitT <= 0f)
            {
                officeVisitT = Random.Range(22f, 38f);
                Enemy best = null;
                float bd = 1e9f;
                foreach (var e in enemies)
                {
                    if (e == null || e.kind == "sudden" || e.sleeping || e.state == "chase" || e.stun > 0f) continue;
                    if (e.hasHome && !e.unleashed && !MX.InRect(e.home, OFFICE_OUT, 2)) continue;
                    float dd = MX.Flat(e.transform.position, doorC);
                    if (dd < bd) { bd = dd; best = e; }
                }
                if (best != null) best.SendTo(OFFICE_OUT);
            }
        }

        // ---------------------------------------------------------------- events
        void RunEvents()
        {
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (J.Has(ev, "done")) continue;
                bool fire = false;
                if (J.Has(ev, "on")) fire = Flag(J.GS(ev, "on"));
                else if (J.Has(ev, "near")) fire = MX.Flat(player.transform.position, MX.W(J.T(ev["near"]))) < J.GF(ev, "r", 120f) / 24f;
                else if (J.Has(ev, "t")) fire = nightT >= J.GF(ev, "t");
                if (!fire) continue;
                ev["done"] = true;
                flags["_ev" + i] = true;
                FireEvent(ev);
                if (state != "play") return;
            }
        }

        void FireEvent(Dictionary<string, object> ev)
        {
            switch (J.GS(ev, "do"))
            {
                case "say": Say(J.GS(ev, "text"), 4f); break;
                case "spawn":
                    {
                        var e = Enemy.Spawn(J.GS(ev, "kind"), J.T(ev["tile"]), chRoot, null, false);
                        e.unleashed = true;
                        e.PickPatrol();
                        enemies.Add(e);
                    }
                    break;
                case "hunt":
                    foreach (var e in enemies)
                    {
                        if (e == null || e.kind != J.GS(ev, "kind")) continue;
                        // still asleep in his pod across the factory: bring him to the hunt
                        if (J.Has(ev, "tile") && MX.Flat(e.transform.position, player.transform.position) > 30f) { e.Wake(true); e.transform.position = MX.W(J.T(ev["tile"])); }
                        e.ForceChase(8f);
                        e.hunter = true;      // always knows where you are (the Squeaky Bone still beats you)
                    }
                    break;
                case "spawn_item": AddItem(J.GS(ev, "type"), J.T(ev["tile"]), true, 0); break;
                case "setflag": SetFlag(J.GS(ev, "flag")); break;
                case "cutscene": StartCutscene(J.GS(ev, "id"), J.GS(ev, "after", "play")); break;
                case "whisper": Speak(J.GS(ev, "who"), J.GS(ev, "say")); Sfx.Play("stinger", 0.3f); break;
                case "blackout":
                    blackoutT = J.GF(ev, "dur", 8f);
                    Sfx.Play("stinger", 0.8f);
                    Shake(0.3f);
                    Speak(J.GS(ev, "who"), J.GS(ev, "say"));
                    { player.flashOn = true; Say("POWER OUT - your flashlight is the only light.", 3.5f); }
                    break;
                case "slam": Sfx.Play("slam", 1f); Shake(0.5f); Say("Something slammed a door nearby...", 3f); break;
                case "peek": Peek(J.GS(ev, "kind")); break;
            }
        }

        void Peek(string kind)
        {
            var cam = player.cam.transform;
            Vector3 fwd = cam.forward;
            fwd.y = 0;
            fwd.Normalize();
            foreach (var dist in new[] { 9f, 7f, 5f, 3f })
            {
                Vector3 p = player.transform.position + fwd * dist;
                if (!level.Walkable(MX.Tile(p))) continue;
                if (Physics.Raycast(cam.position, (p + Vector3.up * 1.4f - cam.position).normalized, dist, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                if (ghost != null) Destroy(ghost);
                ghost = new GameObject("Peek_" + kind);
                ghost.transform.SetParent(chRoot, false);
                ghost.transform.position = p;
                ghost.transform.rotation = Quaternion.LookRotation(-fwd);
                MXModel.Build(kind, ghost.transform, 1f, null);
                MX.SetLayer(ghost, 2);
                PeekStare();   // hold still first, then sting and lunge (ScareDirector.cs)
                return;
            }
        }

        // ---------------------------------------------------------------- cutscenes
        List<object> cutSlides;
        int cutIdx;
        float cutT;
        string cutAfter = "play";
        public int introPage;
        // SESSION QF4: intro_vo timing (see the intro state) and the colour of the current message
        public bool introVo; int introLogged = -1;
        public float introT; public float titleGuard;
        public const float INTRO_GLITCH = 41.2f, INTRO_STATIC = 50.2f, INTRO_TITLE = 50.66f, INTRO_END = 56.2f;
        public Color msgCol = Color.white;

        void StartCutscene(string id, string after)
        {
            if (PlayCinema(id, after)) return;   // a real in-engine cutscene, if there is one
            var cs = J.D(MXData.Story["CUTSCENES"]);
            if (!J.Has(cs, id)) { if (after == "chase") BeginChase(); return; }
            cutSlides = J.L(cs[id]);
            cutIdx = 0;
            cutT = J.GF(J.D(cutSlides[0]), "d", 4f);
            cutAfter = after;
            state = "cutscene";
            Sfx.Play("stinger", 0.7f);
        }

        void TickCutscene(float dt)
        {
            cutT -= dt;
            if (cutT <= 0f || Inp.Down(K.Enter) || Inp.Down(K.Space) || Inp.MouseDown(0))
            {
                cutIdx++;
                if (cutIdx >= cutSlides.Count)
                {
                    foreach (var e0 in enemies) if (e0 != null) e0.frozen = false;   // QF9: any cutscene ending releases the cast
                    state = "play";
                    if (cutAfter == "chase") BeginChase();
                    else if (cutAfter == "next") GoNext();
                    else if (cutAfter == "card") state = "play";
                    else if (cutAfter == "end") state = "glitch";
                    else if (cutAfter == "finale") StartFinale();
                    return;
                }
                cutT = J.GF(J.D(cutSlides[cutIdx]), "d", 4f);
            }
        }

        public string CutSpeaker()
        {
            string t = CutText();
            foreach (var who in new[] { "OMEGA", "X", "LY", "ALLAS", "SAMUEL", "SALDGS" })
                if (t.StartsWith(who + ":")) return who == "OMEGA" ? "omega" : who == "SAMUEL" ? "jones" : who.ToLower();
            return "";
        }

        public string CutText() { return cutSlides == null || cutIdx >= cutSlides.Count ? "" : J.GS(J.D(cutSlides[cutIdx]), "text"); }

        // ---------------------------------------------------------------- chases
        void BeginChase()
        {
            var cfg = J.D(J.Get(ch, "chase_cfg"));
            if (cfg == null) return;
            chaseMode = true;
            trapDone = false;
            // SESSION QF2: the Ignited-style chase bed, two loops layered (Omega's own track where he is
            // the one chasing, with no voice over it)
            MXAudio.Chase(true, true);   // Omega is the chaser: his own track replaces the loop
            player.stamina = 100f;
            foreach (var e in enemies) if (e != null && e.kind != "omega") Destroy(e.gameObject);
            enemies.RemoveAll(x => x == null || x.kind != "omega");
            Enemy omega = enemies.Count > 0 ? enemies[0] : null;
            if (omega == null) { omega = Enemy.Spawn("omega", J.T(cfg["omega_start"]), chRoot, null, false); enemies.Add(omega); }
            omega.Wake(false);
            omega.transform.position = MX.W(J.T(cfg["omega_start"]));
            omega.ForceChase(99f);
            omega.stun = J.GF(cfg, "omega_delay", 0f);
            SetupCeiling(cfg);
            SetupRide(cfg);
            if (Flag("rode_lift") && J.Has(cfg, "ride")) { omega.transform.position = MX.W(RideOmegaTile()); omega.stun = 3f; }
            foreach (var lv in levers) { if (lv.go != null) Destroy(lv.go); foreach (var g in lv.gateGos) Destroy(g); }
            levers.Clear();
            foreach (var o in J.L(J.Get(cfg, "levers"))) MakeLever(J.D(o), false);
            if (J.Has(cfg, "final")) MakeLever(J.D(cfg["final"]), true);
            ambushes = new List<Dictionary<string, object>>();
            foreach (var o in J.L(J.Get(cfg, "ambush"))) ambushes.Add(J.Copy(J.D(o)));
            foreach (var o in J.L(J.Get(cfg, "extra")))
            {
                var l = J.L(o);
                var e = Enemy.Spawn(J.S(l[0]), J.T(l[1]), chRoot, null, false);
                e.ForceChase(6f);
                enemies.Add(e);
            }
            Sfx.Play("stinger", 1f);
            Shake(0.5f);
            Speak("omega", "RUN, SALDGS. RUN!");
            Say(J.GS(cfg, "say", "OMEGA IS HUNTING YOU. Run!"), 5f);
            checkpoint = SaveCheckpoint(); SaveProgress();
        }

        void MakeLever(Dictionary<string, object> d, bool final)
        {
            var lv = new Lever { tile = J.T(d["tile"]), hold = J.GF(d, "hold", 0.7f), final = final };
            foreach (var g in J.L(J.Get(d, "gates"))) lv.gates.Add(J.T(g));
            lv.go = new GameObject(final ? "ShutterLever" : "Lever");
            lv.go.transform.SetParent(chRoot, false);
            lv.go.transform.position = MX.W(lv.tile);
            MX.Prim(PrimitiveType.Cube, lv.go.transform, new Vector3(0, 0.6f, 0), new Vector3(0.4f, 1.2f, 0.4f), MX.Mat(new Color(0.3f, 0.3f, 0.33f), 0.5f, 0f, 0.8f));
            MX.Prim(PrimitiveType.Cylinder, lv.go.transform, new Vector3(0, 1.45f, 0), new Vector3(0.08f, 0.35f, 0.08f), MX.Mat(Color.red, 0.5f, 1.5f));
            MX.SetLayer(lv.go, 2);
            // non-final gates start closed (the lever opens them); the final shutter starts open
            foreach (var t in lv.gates)
            {
                var g = MX.Prim(PrimitiveType.Cube, chRoot, MX.W(t, 1.7f), new Vector3(MX.S, 3.4f, MX.S), MX.Mat(new Color(0.55f, 0.5f, 0.2f), 0.4f, 0f, 0.8f), true);
                g.SetActive(!final);
                lv.gateGos.Add(g);
                if (!final) level.dynBlock[t.x, t.y] = true;
            }
            levers.Add(lv);
        }

        void UpdateChase(float dt)
        {
            TickRide(dt);
            if (state != "play") return;
            TickCeiling(dt);
            foreach (var lv in levers)
            {
                if (lv.done) continue;
                bool near = MX.Flat(player.transform.position, MX.W(lv.tile)) < 2.7f;
                if (player.magnet && near)
                {
                    lv.prog += dt;
                    if (lv.prog >= lv.hold)
                    {
                        lv.done = true;
                        Sfx.Play("slam", 1f);
                        Shake(0.6f);
                        if (lv.final)
                        {
                            foreach (var g in lv.gateGos) g.SetActive(true);
                            foreach (var t in lv.gates) level.dynBlock[t.x, t.y] = true;
                            var fb = J.Has(J.D(ch["chase_cfg"]), "fallback") ? J.T(J.D(ch["chase_cfg"])["fallback"]) : J.T(ch["start"]);
                            foreach (var e in enemies)
                            {
                                if (e == null) continue;
                                if (lv.gates.Contains(MX.Tile(e.transform.position))) e.transform.position = MX.W(fb);
                                e.stun = 25f;
                            }
                            trapDone = true;
                            cinGates = new List<Vector2Int>(lv.gates);
                            StartCutscene("shutter", "play");
                            Say("Locked out. Now get to the exit!", 4f);
                            return;
                        }
                        foreach (var g in lv.gateGos) g.SetActive(false);
                        foreach (var t in lv.gates) level.dynBlock[t.x, t.y] = false;
                        Say("Gate open! Run!", 3f);
                    }
                }
                else lv.prog = Mathf.Max(0f, lv.prog - dt);
            }
            foreach (var a in ambushes)
            {
                if (J.Has(a, "done")) continue;
                if (MX.Flat(player.transform.position, MX.W(J.T(a["trig"]))) > Mathf.Max(2.5f, J.GF(a, "r", 45f) / 24f)) continue;
                a["done"] = true;
                foreach (var o in J.L(J.Get(a, "spawns")))
                {
                    var l = J.L(o);
                    var e = Enemy.Spawn(J.S(l[0]), J.T(l[1]), chRoot, null, false);
                    e.ForceChase(6f);
                    enemies.Add(e);
                }
                Sfx.Play("stinger", 1f);
                Say("AMBUSH!", 2f);
            }
        }
        // ---------------------------------------------------------------- run-through (no hours), endings, warnings
        void FinishPart()
        {
            if (state != "play") return;
            chaseMode = false;
            MXAudio.Chase(false);      // the bed fades out over ~2 s after the chase is lost
            if (J.Has(ch, "final") || chapter + 1 >= MXData.Chapters.Count)
            {
                // ONE ending: Allas's lab behind the secret door -> the vent chase -> the ride -> the lift
                if (!Flag("finale_done")) StartEnding(0);
                return;
            }
            if (J.Has(ch, "end_cutscene")) StartCutscene(J.GS(ch, "end_cutscene"), "next");
            else GoNext();
        }

        void GoNext()
        {
            float keepBattery = player.battery;
            int keepToys = toys;
            var nx = J.D(MXData.Chapters[chapter + 1]);
            bool card = J.Has(nx, "show_card");
            // the next part carries on right where you're standing - no teleport back to a fixed start tile
            Vector3 keepPos = player.transform.position, keepFwd = player.transform.forward;
            bool viaLift = J.Has(ch, "lift");   // riding the service lift takes you somewhere new
            StartChapter(chapter + 1, card);
            if (!card) { player.battery = keepBattery; toys = keepToys; }
            if (!viaLift && level.Walkable(MX.Tile(keepPos)))
            {
                player.Teleport(keepPos);
                keepFwd.y = 0f; if (keepFwd.sqrMagnitude > 0.01f) player.Face(keepFwd.normalized);
                checkpoint = SaveCheckpoint(); SaveProgress();   // dying early in the new part puts you back here, not at the old start
            }
            if (J.Has(nx, "start_cutscene")) StartCutscene(J.GS(nx, "start_cutscene"), card ? "card" : "play");
        }

        // a security bot screeched: call the MXs that live in (or are standing in) its area
        public void AlertArea(Enemy bot, Vector3 pos)
        {
            int n = 0;
            foreach (var e in enemies)
            {
                if (e == null || e == bot || e.kind == "secbot" || e.kind == "sudden" || e.kind == "hush") continue;
                bool belongs = e.hasHome && bot.hasHome && e.home.Equals(bot.home);
                bool inside = bot.hasHome && !e.sleeping && MX.InRect(bot.home, MX.Tile(e.transform.position), 1);
                if (!belongs && !inside) continue;
                if (e.sleeping) e.Wake(false);
                e.state = "chase";
                e.target = pos;
                e.lost = 5f;
                e.lured = false;
                n++;
            }
            string area = string.IsNullOrEmpty(bot.areaName) ? "AREA" : bot.areaName.ToUpper();
            wakeNotes.Add(new KeyValuePair<string, KeyValuePair<Color, float>>("SECURITY BOT ALERTED THE " + area + (n > 0 ? " (" + n + " MX)" : ""),
                new KeyValuePair<Color, float>(MXData.KindColor("secbot"), Time.time + 4.5f)));
            Shake(0.2f);
        }

        public Enemy AllasUnit()
        {
            foreach (var e in enemies) if (e != null && e.kind == "allas") return e;
            return null;
        }

        public bool PlayerLooksAt(Vector3 p)
        {
            if (player.hidden) return false;
            var cam = player.cam.transform;
            Vector3 d = p + Vector3.up * 1.2f - cam.position;
            if (Vector3.Angle(cam.forward, d) > 40f) return false;
            return !Physics.Raycast(cam.position, d.normalized, d.magnitude - 0.3f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        }

        void UpdateWarnings()
        {
            // Those Nights at Fredbear's style warnings: small chips at the top of the screen
            var found = new List<KeyValuePair<float, KeyValuePair<string, Color>>>();
            var counts = new Dictionary<string, int>();
            foreach (var wn in wakeNotes)
                if (wn.Value.Value > Time.time)
                {
                    counts[wn.Key] = 1;
                    found.Add(new KeyValuePair<float, KeyValuePair<string, Color>>(-1f, new KeyValuePair<string, Color>(wn.Key, wn.Value.Key)));
                }
            foreach (var e in enemies)
            {
                if (e == null || e.sleeping) continue;
                float d = e.Dist();
                float prev;
                if (!lastDist.TryGetValue(e, out prev)) prev = d;
                lastDist[e] = d;
                string txt = "";
                if (e.kind == "sudden") { if (e.stare > 30f) txt = "SUDDEN IS WATCHING YOU"; }
                else if (e.kind == "hush") { if (d < 17f && e.state == "chase") txt = "HUSH IS BEHIND YOU"; }
                else if (e.kind == "omega" && chaseMode && allasCallT > 0f) txt = "ALLAS SENT OMEGA 090 AFTER YOU";
                else if (e.kind == "omega" && chaseMode && MX.Flat(e.target, player.transform.position) > 3f) txt = "";
                else if (e.stun <= 0f && d < 23f && (e.state == "chase" || (d < prev - 0.005f && d < 16f))) txt = MXData.Name(e.kind) + " IS APPROACHING";
                if (txt == "") continue;
                if (counts.ContainsKey(txt)) { counts[txt]++; continue; }
                counts[txt] = 1;
                found.Add(new KeyValuePair<float, KeyValuePair<string, Color>>(d, new KeyValuePair<string, Color>(txt, MXData.KindColor(e.kind))));
            }
            found.Sort((a, b) => a.Key.CompareTo(b.Key));
            warnings.Clear();
            for (int i = 0; i < Mathf.Min(3, found.Count); i++)
            {
                string t = found[i].Value.Key;
                if (counts[t] > 1) t += "  x" + counts[t];
                warnings.Add(new KeyValuePair<string, Color>(t, found[i].Value.Value));
            }
        }
    }
}
