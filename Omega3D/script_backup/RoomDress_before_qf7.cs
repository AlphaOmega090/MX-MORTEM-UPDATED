// MX Mortem - fills the wings with the downloaded model packs (Assets/MXMortem/Resources/Props/<Pack>/<Model>).
// Every wing is dressed: storage, greenhouse, kitchen, classrooms, daycare, play wing, plaza and the industrial rooms.
//  * big props (racks, benches, tanks, beds) stand against the walls in rows, one or two tiles long
//  * small clutter (boxes, pots, tools) sits on top of and around the big props
//  * everything keeps 1 tile clear of doors, puzzles, items, steps, stairs, decks, vents, the spawn/exit,
//    existing map props and anything already blocked, so no route, puzzle or MX path changes
//  * a flood fill from the map spawn (and from inside the room) runs before every big prop is kept: if the
//    prop would cut off a single tile that was reachable before, it is removed again and the spot skipped
//  * the layout is fixed by a hash of the tile, so every run is identical
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MXMortem
{
    public static class RoomDress
    {
        // ---------------------------------------------------------------- model catalogue
        class Piece
        {
            public string pack, name;
            public float h;        // height it is scaled to, metres
            public float foot;     // widest it may stand on the floor, metres
            public int len;        // tiles it runs along the wall (big props only)
            public bool big;       // gets a collider, blocks its tiles, casts shadows
            public Color tint;     // colour used when the model brings none of its own
        }

        const string WH = "SkozyWarehouse";      // Skozy_Warehouse_Free_Sample_v1.0
        const string IND = "IndustrialFacility";  // low-poly-industrial-facility-demo
        const string GD = "GardenPack";           // LowPolyGardenPack_v1.0
        const string HY = "HydroponicsPack";      // LowPolyHydroponicsPack_v1.0
        const string KK = "KayKit";               // KayKit_Restaurant_Bits_1.0_FREE (kitchen)
        const string SC = "School";               // LowPolyLibrarySchoolPack_v1.0 (classrooms)
        const string PG = "Playground";           // LowPolyPlaygroundParkPack_v1.0 (daycare, play wing)
        const string AM = "Amusement";            // LowPolyAmusementParkPack_v1.0 (plaza)
        const string EL = "Electrical";           // Electrical_Starter_Sample_3_FBX (power plant)

        static readonly Color wood = new Color(0.62f, 0.44f, 0.26f);
        static readonly Color darkWood = new Color(0.42f, 0.29f, 0.17f);
        static readonly Color steel = new Color(0.55f, 0.58f, 0.6f);
        static readonly Color blue = new Color(0.24f, 0.34f, 0.55f);
        static readonly Color card = new Color(0.7f, 0.53f, 0.34f);
        static readonly Color leaf = new Color(0.27f, 0.53f, 0.22f);
        static readonly Color pot = new Color(0.66f, 0.38f, 0.27f);
        static readonly Color soil = new Color(0.3f, 0.22f, 0.16f);
        static readonly Color plastic = new Color(0.82f, 0.84f, 0.8f);

        static Piece B(string pack, string name, float h, float foot, int len, Color tint)
        { return new Piece { pack = pack, name = name, h = h, foot = foot, len = len, big = true, tint = tint }; }

        static Piece S(string pack, string name, float h, float foot, Color tint)
        { return new Piece { pack = pack, name = name, h = h, foot = foot, len = 1, big = false, tint = tint }; }

        // ---------------------------------------------------------------- rooms
        class Room
        {
            public string area;
            public Piece[] big, small;
            public int bigTarget, smallTarget;
            public bool aisle;      // also run one long rack row down the middle, with a 2-tile aisle either side
        }

        // Storage: pallet racks down the long walls, packing benches, a conveyor run, drum trolleys, pallets of stock
        static readonly Piece[] STORAGE_BIG = {
            B(WH, "SM_WLG_SelectivePalletRack_01", 2.6f, 2.0f, 2, steel),
            B(WH, "SM_WLG_PackingWorkstation_01", 1.15f, 1.9f, 2, wood),
            B(WH, "SM_WLG_SelectivePalletRack_01", 2.6f, 2.0f, 2, steel),
            B(WH, "SM_WLG_GravityRollerConveyor_01", 0.95f, 1.3f, 2, steel),
            B(IND, "pallet_boxes", 1.35f, 1.6f, 1, wood),
            B(WH, "SM_WLG_DrumHandlingTrolley_01", 1.3f, 1.0f, 1, blue),
            B(WH, "SM_WLG_SelectivePalletRack_01", 2.6f, 2.0f, 2, steel),
            B(WH, "SM_WLG_PackingWorkstation_01", 1.15f, 1.9f, 2, wood),
            B(IND, "pallet_boxes", 1.35f, 1.6f, 1, wood),
        };

        static readonly Piece[] STORAGE_SMALL = {
            S(WH, "SM_WLG_CardboardBox_01", 0.55f, 0.9f, card),
            S(WH, "SM_WLG_WoodenShippingCrate_01", 0.8f, 1.0f, wood),
            S(WH, "SM_WLG_IndustrialSteelDrum_01", 0.9f, 0.7f, blue),
            S(IND, "drum_steel_blue", 0.9f, 0.7f, blue),
            S(WH, "SM_WLG_WoodenPallet_01", 0.16f, 1.25f, wood),
            S(WH, "SM_WLG_StorageBin_01", 0.5f, 0.8f, plastic),
            S(WH, "SM_WLG_PackingTapeDispenser_01", 0.3f, 0.5f, steel),
            S(WH, "SM_WLG_CardboardBox_01", 0.42f, 0.7f, card),
        };

        // Greenhouse: raised beds, hydroponic racks and channels, grow tents, tanks, potting benches, garden furniture
        static readonly Piece[] GREENHOUSE_BIG = {
            B(GD, "raised_bed", 0.55f, 1.5f, 2, wood),
            B(HY, "potting_bench", 1.25f, 1.9f, 2, wood),
            B(HY, "pipe_rack", 1.75f, 1.9f, 2, steel),
            B(HY, "nft_channel", 1.25f, 1.9f, 2, plastic),
            B(GD, "garden_table_set", 0.85f, 1.9f, 2, wood),
            B(HY, "water_tank", 1.9f, 1.9f, 1, steel),
            B(HY, "vertical_tower", 2.1f, 0.95f, 1, plastic),
            B(HY, "grow_tent", 2.05f, 1.7f, 1, plastic),
            B(HY, "cold_frame", 1.0f, 1.5f, 2, plastic),
            B(HY, "reservoir", 0.95f, 1.0f, 1, blue),
            B(GD, "compost_bin", 0.6f, 0.8f, 1, darkWood),
            B(GD, "garden_bench", 0.8f, 1.2f, 1, wood),
            B(HY, "cucumber_trellis", 1.8f, 1.2f, 1, leaf),
            B(HY, "dwc_bucket", 0.85f, 0.75f, 1, plastic),
            B(HY, "strawberry_planter", 0.55f, 0.9f, 1, wood),
            B(GD, "raised_bed", 0.55f, 1.5f, 2, wood),
        };

        static readonly Piece[] GREENHOUSE_SMALL = {
            S(GD, "potted_fern", 0.55f, 0.45f, pot),
            S(GD, "potted_flower_red", 0.5f, 0.45f, pot),
            S(GD, "potted_flower_pink", 0.5f, 0.45f, pot),
            S(GD, "potted_cactus", 0.5f, 0.45f, pot),
            S(HY, "basil_pot", 0.55f, 0.45f, pot),
            S(GD, "tulip_patch", 0.45f, 0.7f, leaf),
            S(GD, "lavender_row", 0.45f, 0.9f, leaf),
            S(GD, "sunflower", 1.05f, 0.4f, leaf),
            S(HY, "lettuce_head", 0.3f, 0.45f, leaf),
            S(HY, "seedling_tray", 0.25f, 0.6f, soil),
            S(HY, "nutrient_bottles", 0.3f, 0.45f, plastic),
            S(HY, "ph_meter", 0.4f, 0.2f, plastic),
            S(GD, "watering_can", 0.45f, 0.6f, steel),
            S(HY, "watering_can", 0.45f, 0.7f, blue),
            S(GD, "garden_rake", 1.0f, 0.4f, wood),
            S(GD, "garden_shovel", 0.9f, 0.3f, wood),
            S(GD, "mushroom_cluster", 0.22f, 0.3f, darkWood),
            S(HY, "harvest_crate", 0.35f, 0.65f, wood),
            S(GD, "topiary_ball", 0.65f, 0.45f, leaf),
            S(GD, "rose_bush", 0.55f, 0.5f, leaf),
            S(GD, "garden_gnome", 0.6f, 0.3f, pot),
            S(HY, "fan", 0.7f, 0.4f, steel),
            S(HY, "water_pump", 0.45f, 0.55f, steel),
        };


        // Kitchen: counters, stoves, fridges, ovens, prep tables, plus the small stuff that lives on them
        static readonly Piece[] KITCHEN_BIG = {
            B(KK, "kitchencounter_straight_A", 1.0f, 1.9f, 2, plastic),
            B(KK, "stove_multi", 1.0f, 1.9f, 2, steel),
            B(KK, "kitchencounter_sink", 1.0f, 1.9f, 2, steel),
            B(KK, "kitchencabinet", 2.15f, 1.9f, 2, wood),
            B(KK, "fridge_A", 1.95f, 1.1f, 1, plastic),
            B(KK, "oven", 1.45f, 1.1f, 1, steel),
            B(KK, "kitchentable_A_large", 0.85f, 1.9f, 2, wood),
            B(KK, "kitchentable_B_large", 0.85f, 1.9f, 2, wood),
            B(KK, "stove_single", 1.0f, 1.2f, 1, steel),
            B(KK, "shelf_papertowel", 1.7f, 1.0f, 1, steel),
            B(KK, "kitchencabinet_half", 1.1f, 1.0f, 1, wood),
            B(KK, "stove_multi_countertop", 1.0f, 1.9f, 2, steel),
        };

        static readonly Piece[] KITCHEN_SMALL = {
            S(KK, "bowl", 0.16f, 0.35f, plastic),
            S(KK, "bowl_small", 0.13f, 0.28f, plastic),
            S(KK, "plate", 0.06f, 0.3f, plastic),
            S(KK, "pot_A", 0.28f, 0.4f, steel),
            S(KK, "pan_A", 0.14f, 0.4f, steel),
            S(KK, "cuttingboard", 0.05f, 0.5f, wood),
            S(KK, "knife", 0.04f, 0.35f, steel),
            S(KK, "jar_A_large", 0.34f, 0.3f, plastic),
            S(KK, "jar_B_medium", 0.26f, 0.24f, plastic),
            S(KK, "jar_C_small", 0.18f, 0.18f, plastic),
            S(KK, "ketchup", 0.24f, 0.12f, new Color(0.75f, 0.15f, 0.12f)),
            S(KK, "mustard", 0.24f, 0.12f, new Color(0.85f, 0.7f, 0.15f)),
            S(KK, "menu", 0.3f, 0.25f, card),
            S(KK, "papertowel", 0.26f, 0.2f, plastic),
            S(KK, "food_burger", 0.14f, 0.25f, card),
            S(KK, "crate_buns", 0.3f, 0.45f, wood),
            S(KK, "crate_lettuce", 0.3f, 0.45f, leaf),
            S(KK, "crate_tomatoes", 0.3f, 0.45f, new Color(0.8f, 0.2f, 0.15f)),
        };

        // Classrooms: desks, chairs, book shelves, the board, the teacher's desk, lockers
        static readonly Piece[] CLASS_BIG = {
            B(SC, "bookshelf_tall", 2.1f, 1.9f, 2, wood),
            B(SC, "school_desk", 0.85f, 1.1f, 1, wood),
            B(SC, "bookshelf_low", 1.2f, 1.9f, 2, wood),
            B(SC, "teacher_desk", 0.85f, 1.9f, 2, darkWood),
            B(SC, "locker_row", 2.0f, 1.9f, 2, steel),
            B(SC, "reading_table", 0.8f, 1.9f, 2, wood),
            B(SC, "trophy_case", 1.85f, 1.6f, 2, wood),
            B(SC, "study_carrel", 1.5f, 1.4f, 1, wood),
            B(SC, "reading_armchair", 1.05f, 1.1f, 1, card),
        };

        static readonly Piece[] CLASS_SMALL = {
            S(SC, "book_row", 0.2f, 0.5f, card),
            S(SC, "book_stack", 0.22f, 0.4f, card),
            S(SC, "open_book", 0.06f, 0.4f, card),
            S(SC, "paper_stack", 0.1f, 0.4f, plastic),
            S(SC, "pencil_cup", 0.16f, 0.18f, steel),
            S(SC, "backpack", 0.45f, 0.4f, blue),
            S(SC, "globe", 0.4f, 0.3f, blue),
            S(SC, "microscope", 0.45f, 0.3f, steel),
            S(SC, "desk_lamp", 0.5f, 0.3f, steel),
            S(SC, "school_bell", 0.22f, 0.2f, new Color(0.8f, 0.65f, 0.2f)),
        };

        // Daycare: soft play furniture, toy boxes and the small play kit
        static readonly Piece[] DAYCARE_BIG = {
            B(PG, "playhouse", 2.1f, 2.2f, 2, plastic),
            B(PG, "sandbox", 0.35f, 1.9f, 2, wood),
            B(PG, "spring_rider", 1.0f, 0.8f, 1, new Color(0.85f, 0.4f, 0.45f)),
            B(PG, "seesaw", 0.9f, 1.9f, 2, new Color(0.3f, 0.55f, 0.8f)),
            B(PG, "picnic_table", 0.9f, 1.9f, 2, wood),
            B(PG, "tire_swing", 2.0f, 1.2f, 1, plastic),
            B(PG, "hedge_round", 1.0f, 0.9f, 1, leaf),
            B(PG, "trash_can", 1.0f, 0.6f, 1, steel),
        };

        static readonly Piece[] DAYCARE_SMALL = {
            S(PG, "soccer_ball_toys", 0.35f, 0.4f, plastic),
            S(SC, "backpack", 0.42f, 0.4f, new Color(0.9f, 0.6f, 0.2f)),
            S(SC, "book_stack", 0.2f, 0.4f, card),
            S(SC, "pencil_cup", 0.15f, 0.18f, plastic),
            S(KK, "bowl_small", 0.12f, 0.26f, plastic),
        };

        // Play wing: the big climbing frames and rides
        static readonly Piece[] PLAYWING_BIG = {
            B(PG, "jungle_dome", 2.35f, 2.6f, 2, new Color(0.9f, 0.55f, 0.2f)),
            B(PG, "monkey_bars", 2.1f, 1.9f, 2, steel),
            B(PG, "slide", 1.95f, 1.9f, 2, new Color(0.3f, 0.6f, 0.85f)),
            B(PG, "climbing_frame", 1.95f, 1.9f, 2, new Color(0.85f, 0.35f, 0.35f)),
            B(PG, "swing_set", 2.15f, 2.4f, 2, steel),
            B(PG, "merry_go_round", 1.2f, 2.4f, 2, new Color(0.85f, 0.5f, 0.25f)),
            B(PG, "playhouse", 2.1f, 2.2f, 2, new Color(0.4f, 0.65f, 0.4f)),
        };

        static readonly Piece[] PLAYWING_SMALL = {
            S(PG, "soccer_ball_toys", 0.35f, 0.4f, plastic),
            S(PG, "flower_bed", 0.25f, 0.8f, leaf),
            S(SC, "backpack", 0.4f, 0.4f, blue),
        };

        // Plaza: benches, lamps, kiosks and queue rails for the concourse
        static readonly Piece[] PLAZA_BIG = {
            B(AM, "park_bench", 0.85f, 1.9f, 2, wood),
            B(AM, "park_lamp", 3.2f, 0.6f, 1, steel),
            B(AM, "queue_rails", 1.0f, 1.9f, 2, steel),
            B(AM, "food_kiosk", 2.4f, 1.9f, 2, card),
            B(AM, "ticket_gate", 1.4f, 1.2f, 1, steel),
            B(AM, "trash_bin", 1.0f, 0.6f, 1, steel),
            B(AM, "balloon_dart_game", 2.0f, 1.9f, 2, new Color(0.8f, 0.3f, 0.4f)),
            B(AM, "strength_tester", 2.6f, 1.4f, 1, new Color(0.75f, 0.55f, 0.2f)),
        };

        static readonly Piece[] PLAZA_SMALL = {
            S(AM, "ride_sign", 1.4f, 0.6f, card),
            S(KK, "menu", 0.3f, 0.25f, card),
            S(SC, "paper_stack", 0.1f, 0.4f, plastic),
            S(PG, "soccer_ball_toys", 0.32f, 0.4f, plastic),
        };

        // Production / power plant / generator hall / innovation: industrial fittings on top of the warehouse kit
        static readonly Piece[] IND_BIG = {
            B(WH, "SM_WLG_PackingWorkstation_01", 1.15f, 1.9f, 2, wood),
            B(IND, "pallet_boxes", 1.35f, 1.6f, 1, wood),
            B(WH, "SM_WLG_GravityRollerConveyor_01", 0.95f, 1.3f, 2, steel),
            B(WH, "SM_WLG_DrumHandlingTrolley_01", 1.3f, 1.0f, 1, blue),
            B(IND, "drum_steel_blue", 0.9f, 0.7f, 1, blue),
            B(WH, "SM_WLG_SelectivePalletRack_01", 2.6f, 2.0f, 2, steel),
        };

        static readonly Piece[] IND_SMALL = {
            S(WH, "SM_WLG_CardboardBox_01", 0.55f, 0.9f, card),
            S(WH, "SM_WLG_StorageBin_01", 0.5f, 0.8f, plastic),
            S(WH, "SM_WLG_WoodenPallet_01", 0.16f, 1.25f, wood),
            S(IND, "drum_steel_blue", 0.85f, 0.65f, blue),
            S(IND, "beacon", 0.45f, 0.35f, new Color(0.85f, 0.2f, 0.15f)),
            S(IND, "fuse", 0.3f, 0.2f, new Color(0.85f, 0.75f, 0.3f)),
            S(WH, "SM_WLG_PackingTapeDispenser_01", 0.3f, 0.5f, steel),
        };

        static readonly Piece[] POWER_BIG = {
            B(IND, "generator", 1.9f, 1.9f, 2, steel),
            B(IND, "fuse_box", 1.3f, 1.0f, 1, steel),
            B(IND, "pallet_boxes", 1.35f, 1.6f, 1, wood),
            B(IND, "drum_steel_blue", 0.9f, 0.7f, 1, blue),
            B(EL, "Electrical_Starter_Sample_3", 1.6f, 1.4f, 1, steel),
            B(WH, "SM_WLG_DrumHandlingTrolley_01", 1.3f, 1.0f, 1, blue),
            B(WH, "SM_WLG_PackingWorkstation_01", 1.15f, 1.9f, 2, wood),
        };

        static readonly Piece[] POWER_SMALL = {
            S(IND, "fuse", 0.3f, 0.2f, new Color(0.85f, 0.75f, 0.3f)),
            S(IND, "beacon", 0.45f, 0.35f, new Color(0.85f, 0.2f, 0.15f)),
            S(IND, "batten_fluorescent", 0.3f, 0.9f, plastic),
            S(WH, "SM_WLG_IndustrialSteelDrum_01", 0.9f, 0.7f, blue),
            S(WH, "SM_WLG_StorageBin_01", 0.5f, 0.8f, plastic),
            S(WH, "SM_WLG_CardboardBox_01", 0.5f, 0.8f, card),
        };

        static readonly Piece[] GEN_BIG = {
            B(IND, "generator", 1.9f, 1.9f, 2, steel),
            B(IND, "pallet_boxes", 1.35f, 1.6f, 1, wood),
            B(IND, "fuse_box", 1.3f, 1.0f, 1, steel),
            B(WH, "SM_WLG_GravityRollerConveyor_01", 0.95f, 1.3f, 2, steel),
            B(WH, "SM_WLG_DrumHandlingTrolley_01", 1.3f, 1.0f, 1, blue),
        };

        static readonly Piece[] INNOV_BIG = {
            B(WH, "SM_WLG_PackingWorkstation_01", 1.15f, 1.9f, 2, wood),
            B(WH, "SM_WLG_GravityRollerConveyor_01", 0.95f, 1.3f, 2, steel),
            B(IND, "pallet_boxes", 1.35f, 1.6f, 1, wood),
            B(WH, "SM_WLG_SelectivePalletRack_01", 2.6f, 2.0f, 2, steel),
            B(IND, "drum_steel_blue", 0.9f, 0.7f, 1, blue),
        };

        static readonly Room[] ROOMS = {
            new Room { area = "storage", big = STORAGE_BIG, small = STORAGE_SMALL, bigTarget = 22, smallTarget = 44, aisle = true },
            new Room { area = "greenhouse", big = GREENHOUSE_BIG, small = GREENHOUSE_SMALL, bigTarget = 20, smallTarget = 50 },
            new Room { area = "kitchen", big = KITCHEN_BIG, small = KITCHEN_SMALL, bigTarget = 16, smallTarget = 40, aisle = true },
            new Room { area = "classrooms", big = CLASS_BIG, small = CLASS_SMALL, bigTarget = 18, smallTarget = 44 },
            new Room { area = "daycare", big = DAYCARE_BIG, small = DAYCARE_SMALL, bigTarget = 12, smallTarget = 26 },
            new Room { area = "playwing", big = PLAYWING_BIG, small = PLAYWING_SMALL, bigTarget = 12, smallTarget = 18 },
            new Room { area = "plaza", big = PLAZA_BIG, small = PLAZA_SMALL, bigTarget = 16, smallTarget = 26 },
            new Room { area = "production", big = IND_BIG, small = IND_SMALL, bigTarget = 18, smallTarget = 34, aisle = true },
            new Room { area = "powerplant", big = POWER_BIG, small = POWER_SMALL, bigTarget = 14, smallTarget = 26 },
            new Room { area = "genhall", big = GEN_BIG, small = IND_SMALL, bigTarget = 14, smallTarget = 26, aisle = true },
            new Room { area = "innovation", big = INNOV_BIG, small = IND_SMALL, bigTarget = 12, smallTarget = 24, aisle = true },
            new Room { area = "depot", big = STORAGE_BIG, small = STORAGE_SMALL, bigTarget = 18, smallTarget = 34 },
        };

        // packs whose models all share one colour atlas
        static readonly Dictionary<string, string> ATLAS = new Dictionary<string, string> {
            { WH, "Props/" + WH + "/StockPalette_v2_BaseColor" },
            { IND, "Props/" + IND + "/atlas" },
            { KK, "Props/" + KK + "/restaurantbits_texture" },
        };

        // ---------------------------------------------------------------- state
        static Shader lit;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Queue<Vector2Int> queue = new Queue<Vector2Int>();
        static readonly Vector2Int[] DIRS = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { mats.Clear(); lit = null; queue.Clear(); }

        // a stable random number per tile (same layout every run)
        static float H(int x, int y, int salt)
        {
            unchecked
            {
                int h = x * 73856093 ^ y * 19349663 ^ salt * 83492791;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / 2147483647f;
            }
        }

        public static void Build(Level lv)
        {
            if (lv == null || MXData.Map == null || MXData.Chapters == null) return;
            var root = new GameObject("RoomDress").transform;
            root.SetParent(lv.transform, false);
            var prot = Protected(lv);
            foreach (var room in ROOMS)
            {
                var r = MX.Area(room.area);
                if (r.width <= 0 || r.height <= 0) continue;
                var g = new GameObject("dress_" + room.area).transform;
                g.SetParent(root, false);
                int big, small, skipped;
                Dress(lv, g, room, prot, out big, out small, out skipped);
                StaticBatchingUtility.Combine(g.gameObject);
                Debug.Log("DRESS " + room.area + " big=" + big + " small=" + small + " skipped=" + skipped);
            }
        }

        // ---------------------------------------------------------------- what must stay clear
        static HashSet<Vector2Int> Protected(Level lv)
        {
            var s = new HashSet<Vector2Int>();
            foreach (var o in MXData.Chapters)
            {
                var c = J.D(o);
                if (c == null) continue;
                foreach (var o2 in J.L(J.Get(c, "doors")))
                    foreach (var o3 in J.L(J.Get(J.D(o2), "tiles"))) s.Add(J.T(o3));
                foreach (var o2 in J.L(J.Get(c, "puzzles")))
                {
                    var p = J.D(o2);
                    if (p != null && J.Has(p, "tile")) s.Add(J.T(p["tile"]));
                }
                foreach (var o2 in J.L(J.Get(c, "items")))
                {
                    var it = J.L(o2);
                    if (it.Count >= 2) s.Add(J.T(it[1]));
                }
                foreach (var o2 in J.L(J.Get(c, "tapes")))
                {
                    var tp = J.L(o2);
                    for (int i = 1; i < tp.Count; i++) s.Add(J.T(tp[i]));
                }
                foreach (var o2 in J.L(J.Get(c, "batteries"))) s.Add(J.T(o2));
                foreach (var o2 in J.L(J.Get(c, "steps")))
                {
                    var st = J.D(o2);
                    if (st == null) continue;
                    if (J.Has(st, "at")) s.Add(J.T(st["at"]));
                    foreach (var o3 in J.L(J.Get(st, "reach"))) s.Add(J.T(o3));
                }
                foreach (var k in new[] { "start", "exit" })
                    if (J.Has(c, k)) s.Add(J.T(c[k]));
            }
            foreach (var k in new[] { "spawn", "exit" })
                if (J.Has(MXData.Map, k)) s.Add(J.T(MXData.Map[k]));
            foreach (var o in J.L(J.Get(MXData.Map, "hooks")))
            {
                var l = J.L(o);
                if (l.Count >= 2) s.Add(new Vector2Int(J.I(l[0]), J.I(l[1])));
            }
            foreach (var o in J.L(J.Get(MXData.Map, "ballpit"))) s.Add(J.T(o));
            foreach (var o in J.L(J.Get(MXData.Map, "steam"))) s.Add(J.T(o));
            var statues = J.D(J.Get(MXData.Map, "statues"));
            if (statues != null)
                foreach (var kv in statues)
                {
                    var p = kv.Key.Split(',');
                    int sx, sy;
                    if (p.Length == 2 && int.TryParse(p[0], out sx) && int.TryParse(p[1], out sy)) s.Add(new Vector2Int(sx, sy));
                }
            foreach (var kv in MXData.Props) s.Add(kv.Key);       // the map's own props
            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                {
                    if (lv.deck[x, y] != 0) s.Add(new Vector2Int(x, y));       // decks
                    if (MXData.Theme[x, y] == 19) s.Add(new Vector2Int(x, y)); // crawl vents
                    int gv = MXData.Grid[x, y];
                    if (gv == 3 || gv == 4) s.Add(new Vector2Int(x, y));       // doorways
                }
            foreach (var st in lv.stairs)   // stair flights
            {
                var a = st.bottom;
                var b = st.top;
                int dx = System.Math.Sign(b.x - a.x), dy = System.Math.Sign(b.y - a.y);
                var t = a;
                for (int i = 0; i < 16; i++)
                {
                    s.Add(t);
                    if (t == b) break;
                    t = new Vector2Int(t.x + dx, t.y + dy);
                }
            }
            return s;
        }

        // free floor, nothing of the game standing on it
        static bool Open(Level lv, Vector2Int t)
        {
            if (!lv.InB(t)) return false;
            if (lv.IsWall(t) || lv.IsProp(t) || lv.IsVent(t)) return false;
            if (MXData.Grid[t.x, t.y] != 0) return false;
            if (lv.deck[t.x, t.y] != 0 || lv.staticBlock[t.x, t.y] || lv.dynBlock[t.x, t.y]) return false;
            return true;
        }

        // on, or next to, something the game needs
        static bool Near(Level lv, HashSet<Vector2Int> prot, Vector2Int t)
        {
            if (!Open(lv, t)) return true;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (prot.Contains(new Vector2Int(t.x + dx, t.y + dy))) return true;
            return false;
        }

        // ---------------------------------------------------------------- one room
        static void Dress(Level lv, Transform root, Room room, HashSet<Vector2Int> prot, out int bigPlaced, out int smallPlaced, out int skipped)
        {
            bigPlaced = 0; smallPlaced = 0; skipped = 0;
            var r = MX.Area(room.area);
            var open = new List<Vector2Int>();
            for (int y = r.y; y < r.y + r.height; y++)
                for (int x = r.x; x < r.x + r.width; x++)
                {
                    var t = new Vector2Int(x, y);
                    if (Open(lv, t)) open.Add(t);
                }
            if (open.Count == 0) return;
            var openSet = new HashSet<Vector2Int>(open);

            // distance to the nearest wall, through open floor
            var dist = new Dictionary<Vector2Int, int>();
            var q = new Queue<Vector2Int>();
            foreach (var t in open)
            {
                bool edge = false;
                foreach (var d in DIRS)
                {
                    var n = t + d;
                    if (!openSet.Contains(n) || !MX.InRect(r, n)) { edge = true; break; }
                }
                if (edge) { dist[t] = 1; q.Enqueue(t); }
            }
            while (q.Count > 0)
            {
                var t = q.Dequeue();
                int nd = dist[t] + 1;
                foreach (var d in DIRS)
                {
                    var n = t + d;
                    if (!openSet.Contains(n) || dist.ContainsKey(n)) continue;
                    dist[n] = nd;
                    q.Enqueue(n);
                }
            }

            // wall tiles the props can stand on, in reading order so the rows run tidily along each wall
            var cand = new List<Vector2Int>();
            foreach (var t in open)
            {
                int d;
                if (!dist.TryGetValue(t, out d) || d != 1) continue;
                if (Near(lv, prot, t)) continue;
                cand.Add(t);
            }
            cand.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            if (cand.Count == 0) return;

            // where a big prop may go: against a wall, or (storage) down the middle of the room in one row
            var jobs = new List<Placement>();
            foreach (var t in cand)
            {
                Vector2Int into = Vector2Int.zero;
                foreach (var d in DIRS)
                {
                    var n = t + d;
                    if (!openSet.Contains(n) || !MX.InRect(r, n) || lv.IsWall(n)) { into = -d; break; }
                }
                if (into == Vector2Int.zero) continue;
                jobs.Add(new Placement { tile = t, into = into, minDist = 1 });
            }
            if (room.aisle)
            {
                // the roomiest middle row: at least two clear tiles between the row and every wall
                int bestY = -1, bestCount = 0;
                for (int y = r.y + 3; y <= r.y + r.height - 4; y++)
                {
                    int c = 0;
                    for (int x = r.x + 2; x < r.x + r.width - 2; x++)
                    {
                        var t = new Vector2Int(x, y);
                        int d;
                        if (!openSet.Contains(t) || !dist.TryGetValue(t, out d) || d < 3) continue;
                        if (Near(lv, prot, t)) continue;
                        c++;
                    }
                    if (c > bestCount) { bestCount = c; bestY = y; }
                }
                if (bestY >= 0 && bestCount >= 3)
                    for (int x = r.x + 2; x < r.x + r.width - 2; x++)
                        jobs.Add(new Placement { tile = new Vector2Int(x, bestY), into = Vector2Int.up, minDist = 3 });
            }

            // every tile the game can reach from the map spawn, and from inside this room
            var seeds = new List<Vector2Int>();
            if (J.Has(MXData.Map, "spawn")) seeds.Add(J.T(MXData.Map["spawn"]));
            seeds.Add(cand[0]);
            var snaps = new List<bool[]>();
            for (int i = 0; i < seeds.Count; i++)
            {
                var s = new bool[lv.W * lv.H];
                Flood(lv, seeds[i], s);
                snaps.Add(s);
            }
            Debug.Log("DRESSSCAN " + room.area + " open=" + open.Count + " cand=" + cand.Count);

            var used = new HashSet<Vector2Int>();
            var placedBounds = new List<KeyValuePair<Vector3, Bounds>>();
            int pick = 0;
            foreach (var job in jobs)
            {
                var t = job.tile;
                var into = job.into;
                if (bigPlaced >= room.bigTarget) break;
                if (used.Contains(t)) continue;
                bool alongX = into.y != 0;   // the wall runs along X
                var along = alongX ? new Vector2Int(1, 0) : new Vector2Int(0, 1);

                Piece use = null;
                var foot = new List<Vector2Int>();
                for (int attempt = 0; attempt < room.big.Length; attempt++)
                {
                    var p = room.big[(pick + attempt) % room.big.Length];
                    var ft = new List<Vector2Int>();
                    bool fit = true;
                    for (int i = 0; i < p.len; i++)
                    {
                        var f = t + along * i;
                        if (!openSet.Contains(f) || !MX.InRect(r, f) || Near(lv, prot, f) || used.Contains(f)) { fit = false; break; }
                        if (job.minDist == 1 && !cand.Contains(f)) { fit = false; break; }
                        int d2;
                        if (!dist.TryGetValue(f, out d2) || d2 < job.minDist) { fit = false; break; }
                        ft.Add(f);
                    }
                    if (!fit) continue;
                    use = p; foot = ft;
                    pick = (pick + attempt + 1) % room.big.Length;
                    break;
                }
                if (use == null) continue;

                var centre = Vector3.zero;
                foreach (var f in foot) centre += MX.W(f);
                centre /= foot.Count;
                var intoWorld = new Vector3(into.x, 0f, -into.y);
                // local +Z faces into the room from its wall (tile +y is world -Z)
                float yaw = Mathf.Atan2(into.x, -into.y) * Mathf.Rad2Deg;

                Bounds b;
                var holder = Spawn(use, root, centre, yaw, out b);
                if (holder == null) { skipped++; continue; }

                // stand it right back against its wall, filling the middle of its footprint
                float depth = 1f;
                bool any = false;
                var wb = new Bounds(centre, Vector3.zero);
                foreach (var r2 in holder.GetComponentsInChildren<Renderer>())
                {
                    if (!any) { wb = r2.bounds; any = true; } else wb.Encapsulate(r2.bounds);
                }
                if (any) depth = into.y != 0 ? wb.size.z : wb.size.x;
                var pos = centre - intoWorld * Mathf.Max(0f, MX.S * 0.5f - depth * 0.5f - 0.08f);
                holder.position = pos;
                b.center += pos - centre;

                foreach (var f in foot) { lv.staticBlock[f.x, f.y] = true; lv.dynBlock[f.x, f.y] = true; }

                // nothing that could be reached before may become unreachable (the prop's own tiles excepted)
                bool safe = true;
                var cur = new List<bool[]>();
                for (int i = 0; i < seeds.Count; i++)
                {
                    var now = new bool[lv.W * lv.H];
                    Flood(lv, seeds[i], now);
                    cur.Add(now);
                    if (safe && !HoldsAll(snaps[i], now, foot, lv)) safe = false;
                }
                if (!safe)
                {
                    foreach (var f in foot) { lv.staticBlock[f.x, f.y] = false; lv.dynBlock[f.x, f.y] = false; }
                    Object.DestroyImmediate(holder.gameObject);
                    skipped++;
                    continue;
                }
                for (int i = 0; i < seeds.Count; i++) snaps[i] = cur[i];

                foreach (var f in foot) used.Add(f);
                bigPlaced++;
                placedBounds.Add(new KeyValuePair<Vector3, Bounds>(pos, b));
            }

            // small clutter: on top of the big props, then clusters around them
            foreach (var kv in placedBounds)
            {
                if (smallPlaced >= room.smallTarget) break;
                int n = 1 + (int)(H((int)kv.Key.x, (int)kv.Key.z, 7) * 2.99f);
                for (int i = 0; i < n && smallPlaced < room.smallTarget; i++)
                {
                    var p = room.small[(int)(H((int)kv.Key.x + i * 13, (int)kv.Key.z + i * 7, 31) * room.small.Length) % room.small.Length];
                    float ox = (H((int)kv.Key.x + i, (int)kv.Key.z, 3) - 0.5f) * kv.Value.size.x * 0.55f;
                    float oz = (H((int)kv.Key.x, (int)kv.Key.z + i, 5) - 0.5f) * kv.Value.size.z * 0.55f;
                    var pos = kv.Key + new Vector3(kv.Value.center.x + ox, kv.Value.max.y - 0.02f, kv.Value.center.z + oz);
                    Bounds bb;
                    if (Spawn(p, root, pos, H((int)pos.x, (int)pos.z, 11) * 360f, out bb) != null) smallPlaced++;
                }
            }

            // clusters on the floor, kept off the big props and away from anything the game needs
            var loose = new List<Vector2Int>();
            foreach (var t in open)
            {
                if (lv.staticBlock[t.x, t.y]) continue;
                if (Near(lv, prot, t)) continue;
                loose.Add(t);
            }
            int guard = 0;
            while (smallPlaced < room.smallTarget && loose.Count > 0 && guard++ < loose.Count * 2)
            {
                var t = loose[(int)(H(guard, loose.Count, 17) * loose.Count) % loose.Count];
                loose.Remove(t);
                int n = 2 + (int)(H(t.x, t.y, 19) * 2.99f);
                for (int i = 0; i < n && smallPlaced < room.smallTarget; i++)
                {
                    var p = room.small[(int)(H(t.x + i * 5, t.y + i * 3, 23) * room.small.Length) % room.small.Length];
                    var pos = MX.W(t) + new Vector3((H(t.x + i, t.y, 29) - 0.5f) * 1.1f, 0f, (H(t.x, t.y + i, 37) - 0.5f) * 1.1f);
                    Bounds bb;
                    if (Spawn(p, root, pos, H((int)pos.x, (int)pos.z, 41) * 360f, out bb) != null) smallPlaced++;
                }
            }
        }

        struct Placement { public Vector2Int tile, into; public int minDist; }

        // ---------------------------------------------------------------- one model
        static Transform Spawn(Piece p, Transform parent, Vector3 pos, float yaw, out Bounds b)
        {
            b = new Bounds();
            var prefab = Resources.Load<GameObject>("Props/" + p.pack + "/" + p.name);
            if (prefab == null) return null;
            var holder = new GameObject("dress_" + p.name).transform;
            holder.SetParent(parent, false);
            holder.position = pos;
            holder.rotation = Quaternion.Euler(0f, yaw, 0f);
            var inst = Object.Instantiate(prefab, holder, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = prefab.transform.localRotation;   // keep the FBX axis fix
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            Materials(inst, p);

            var bb = PropFit.Measure(inst, holder);
            if (bb.size.y < 0.001f) { Object.DestroyImmediate(holder.gameObject); return null; }
            // long pieces line up with the wall they stand on
            if (p.len > 1 && bb.size.z > bb.size.x * 1.15f)
            {
                holder.rotation = Quaternion.Euler(0f, yaw + 90f, 0f);
                bb = PropFit.Measure(inst, holder);
            }
            // real-world size from the model's own renderer bounds
            float k = p.h / bb.size.y;
            float wide = Mathf.Max(0.001f, Mathf.Max(bb.size.x, bb.size.z));
            float cap = p.len > 1 ? MX.S * p.len - 0.25f : p.foot;
            k = Mathf.Min(k, cap / wide);
            k = Mathf.Min(k, (MX.WALL_H - 0.4f) / bb.size.y);
            inst.transform.localScale *= k;
            bb = PropFit.Measure(inst, holder);
            inst.transform.localPosition -= new Vector3(bb.center.x, bb.min.y, bb.center.z);
            b = PropFit.Measure(inst, holder);

            if (p.big)   // big props: monsters path around them
            {
                var col = holder.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(b.center.x, b.size.y * 0.5f, b.center.z);
                col.size = new Vector3(Mathf.Max(0.3f, b.size.x * 0.92f), b.size.y, Mathf.Max(0.3f, b.size.z * 0.92f));
            }
            else
            {
                foreach (var r in holder.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var r in holder.GetComponentsInChildren<Renderer>()) r.receiveShadows = true;
            return holder;
        }

        // URP materials: the pack's colour atlas when it has one, otherwise the colour the FBX carries
        static void Materials(GameObject g, Piece p)
        {
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            string ap;
            Texture atlas = ATLAS.TryGetValue(p.pack, out ap) ? Resources.Load<Texture2D>(ap) : null;
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var src = r.sharedMaterials;
                var dst = new Material[Mathf.Max(1, src.Length)];
                for (int i = 0; i < dst.Length; i++)
                {
                    var s = i < src.Length ? src[i] : null;
                    Texture tex = atlas;
                    Color col = p.tint;
                    if (s != null)
                    {
                        if (s.HasProperty("_BaseColor")) col = s.GetColor("_BaseColor");
                        else if (s.HasProperty("_Color")) col = s.color;
                        if (tex == null && s.HasProperty("_MainTex") && s.mainTexture != null) tex = s.mainTexture;
                    }
                    float hi = Mathf.Max(col.r, Mathf.Max(col.g, col.b));
                    float lo = Mathf.Min(col.r, Mathf.Min(col.g, col.b));
                    if (tex != null && p.pack == KK) col = Color.white;      // the restaurant kit paints everything from its atlas
                    if (hi - lo < 0.05f && (hi > 0.93f || hi < 0.06f)) col = p.tint;   // the importer left it white or black
                    string key = p.pack + "|" + (s != null ? s.name : "-") + "|" + (tex != null ? tex.name : "") + "|" + ColorUtility.ToHtmlStringRGB(col);
                    Material m;
                    if (!mats.TryGetValue(key, out m) || m == null)
                    {
                        m = new Material(lit);
                        m.name = "dress_" + p.name;
                        m.SetColor("_BaseColor", col);
                        m.color = col;
                        if (tex != null) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
                        m.SetFloat("_Smoothness", 0.22f);
                        m.SetFloat("_Metallic", p.pack == IND ? 0.35f : 0f);
                        mats[key] = m;
                    }
                    dst[i] = m;
                }
                r.sharedMaterials = dst;
            }
        }

        // ---------------------------------------------------------------- routes
        static bool Walk(Level lv, Vector2Int t)
        {
            return lv.Walkable(t) && !lv.staticBlock[t.x, t.y];
        }

        // flood fill the walkable tiles out from seed into dest
        static void Flood(Level lv, Vector2Int seed, bool[] dest)
        {
            if (!Walk(lv, seed)) return;
            queue.Clear();
            queue.Enqueue(seed);
            dest[seed.x * lv.H + seed.y] = true;
            while (queue.Count > 0)
            {
                var t = queue.Dequeue();
                foreach (var d in DIRS)
                {
                    var nb = t + d;
                    if (!lv.InB(nb)) continue;
                    int idx = nb.x * lv.H + nb.y;
                    if (dest[idx] || !Walk(lv, nb)) continue;
                    dest[idx] = true;
                    queue.Enqueue(nb);
                }
            }
        }

        // every tile reachable before is still reachable, except the ones this prop now stands on
        static bool HoldsAll(bool[] before, bool[] now, List<Vector2Int> foot, Level lv)
        {
            for (int i = 0; i < before.Length; i++)
            {
                if (!before[i] || now[i]) continue;
                bool mine = false;
                foreach (var f in foot) if (f.x * lv.H + f.y == i) { mine = true; break; }
                if (!mine) return false;
            }
            return true;
        }
    }
}
