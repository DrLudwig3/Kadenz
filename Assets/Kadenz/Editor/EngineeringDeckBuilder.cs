using System.Collections.Generic;
using System.Linq;
using Kadenz.Content;
using Kadenz.Core.Sequences;
using Kadenz.Hub;
using UnityEditor;
using UnityEngine;

namespace Kadenz.Editor
{
    /// <summary>
    /// Engineers' part of the airship: a hull-shaped main deck around the boiler house, a round stern deck and
    /// one gondola per slot. Seen from above, +Z is the bow. "Out" is the distance from the ship's centre line.
    /// The bridges are at the far ends of the gondolas: walking there from the crates is a detour, throwing a
    /// token straight across the gap is not (about 4 to 5 m; a throw carries about 5 to the same height).
    /// </summary>
    public static partial class ContentBuilder
    {
        // Right half of the hull, bow to stern; mirrored for the left.
        private static readonly Vector2[] s_hull =
        {
            new Vector2(0f, 12.5f), new Vector2(2f, 11.2f), new Vector2(3.9f, 9.4f), new Vector2(HullHalfWidth, 7.2f),
            new Vector2(HullHalfWidth, -5.2f), new Vector2(2.6f, -9.2f),
        };

        private const float HullHalfWidth = 5.2f;
        private const float RearFloor = -1.2f;
        private const float SternRadius = 2.3f;
        private const float BridgeWidth = 0.9f;
        private const float RailHeight = 0.45f;
        private const float SocketSpacing = 0.5f;
        private const float CatwalkWidth = 1.1f;
        private const float CatwalkHalfLength = 2.6f;
        private const float HouseHalfWidth = 2.2f;
        private const float HouseHeight = 1.6f;
        private const float PodRadius = 0.6f;
        private const float PodCenterY = 0.35f;
        private const float NicheHeight = 0.5f;
        private const float NicheDepth = 0.48f;
        private static readonly Vector3 s_stern = new Vector3(0f, 0f, -10.4f);
        // Players start and come back between the deckhouse and the stern deck.
        private static readonly Vector3 s_arrival = new Vector3(0f, 0f, -7.1f);
        private const float CargoDropHeight = 6f;
        private const float HouseHalfLength = 4.5f;
        private static readonly Vector2 s_playHalfExtents = new Vector2(15f, 16f);

        /// <summary>Where a slot's gondola hangs. The bridge goes from the edge of the hull to the catwalk, points as (out, z).</summary>
        private readonly struct GondolaSpot
        {
            public readonly string Name;
            public readonly float Side;
            public readonly float Inner;
            public readonly float Z;
            /// <summary>Height of the catwalk; the main deck is at 0.</summary>
            public readonly float Floor;
            public readonly Vector2 BridgeStart;
            public readonly Vector2 BridgeEnd;

            public GondolaSpot(string name, float side, float inner, float z, float floor, Vector2 bridgeStart, float bridgeEndZ)
            {
                Name = name;
                Side = side;
                Inner = inner;
                Z = z;
                Floor = floor;
                BridgeStart = bridgeStart;
                BridgeEnd = new Vector2(inner, bridgeEndZ);
            }

            public float Outer => Inner + CatwalkWidth;

            /// <summary>A point of the gondola, <paramref name="y"/> above its floor.</summary>
            public Vector3 At(float distanceOut, float y, float z) => new Vector3(Side * distanceOut, Floor + y, z);

            public Vector2 Plan(float distanceOut, float z) => new Vector2(Side * distanceOut, z);
        }

        // One per slot; the last one is out of order until an upgrade repairs it. The rear ones hang lower, so
        // their guns fire below the front ones. Not higher: a throw would not get up there.
        private static readonly GondolaSpot[] s_gondolas =
        {
            new GondolaSpot("FrontLeft", -1f, 8.4f, 4.2f, 0f, new Vector2(HullHalfWidth, 6f), 6f),
            new GondolaSpot("FrontRight", 1f, 8.4f, 4.2f, 0f, new Vector2(HullHalfWidth, 6f), 6f),
            new GondolaSpot("RearLeft", -1f, 7.7f, -5f, RearFloor, new Vector2(4.42f, -6.4f), -6.9f),
            new GondolaSpot("RearRight", 1f, 7.7f, -5f, RearFloor, new Vector2(4.42f, -6.4f), -6.9f),
        };

        private static void BuildDeck(MissionTuning tuning)
        {
            var greybox = new GameObject("Greybox_Deck").transform;
            BuildHull(greybox);
            BuildBoilerHouse(greybox);

            var logic = new GameObject("EngineeringDeck");
            var room = logic.AddComponent<CrewRoom>();
            var deck = logic.AddComponent<EngineeringDeck>();
            var interactables = new List<Object>();
            var sockets = new List<Object>();
            var signs = new Object[Loadout.MaxSlots];
            var levers = new Object[Loadout.MaxSlots];
            var damage = new Object[Loadout.MaxSlots];
            var flashes = new Object[Loadout.MaxSlots];
            for (var slot = 0; slot < Loadout.MaxSlots; slot++)
            {
                var gondola = Child($"Gondola_{slot + 1}_{s_gondolas[slot].Name}", logic.transform, Vector3.zero);
                (signs[slot], levers[slot], damage[slot], flashes[slot]) = BuildGondola(gondola.transform, slot, s_gondolas[slot], sockets, interactables);
            }

            var propellers = new Object[Loadout.Propellers];
            for (var i = 0; i < propellers.Length; i++) propellers[i] = BuildPropeller(logic.transform, i, sockets, interactables);
            var machineRoom = BuildMachineRoomDoor(logic.transform);
            interactables.Add(machineRoom);
            // The stern deck stays free for what the pilot catches.
            Primitive(PrimitiveType.Cylinder, "SM_CargoMark", greybox, s_stern + Vector3.up * 0.005f, new Vector3(2f, 0.005f, 2f), Mat("M_Battery"), collider: false);
            Primitive(PrimitiveType.Cylinder, "SM_CargoMarkInner", greybox, s_stern + Vector3.up * 0.01f, new Vector3(1.75f, 0.005f, 1.75f), Mat("M_Floor"), collider: false);
            var cargoDrop = Child("CargoDrop", logic.transform, s_stern + Vector3.up * CargoDropHeight);

            // Hatches of the boiler house: neutral tokens and attack on the left, the special ones on the right.
            var tokens = tuning.Library.Tokens;
            for (var i = 0; i < tokens.Length; i++)
            {
                var side = i < 4 ? -1f : 1f;
                interactables.Add(BuildCrate(logic.transform, tuning.Library, tokens[i].Symbol, new Vector3(side * (HouseHalfWidth + 0.3f), 0f, 1.8f - i % 4 * 1.2f), side));
            }

            var spawnRoot = Child("SpawnPoints", logic.transform, Vector3.zero).transform;
            var spawns = new Object[4];
            for (var i = 0; i < spawns.Length; i++)
                spawns[i] = Child($"Spawn_{i + 1:00}", spawnRoot, s_arrival + new Vector3(i % 2 == 0 ? -0.55f : 0.55f, 0f, i < 2 ? 0.45f : -0.55f)).transform;
            var respawn = Child("Anchor_Respawn", logic.transform, s_arrival);

            AssignArray(room, "_zones", new Object[0]);
            AssignArray(room, "_spawnPoints", spawns);
            AssignArray(room, "_interactables", interactables.ToArray());
            AssignArray(room, "_props", new Object[0]);
            Assign(room, "_targetPrompt", BuildPrompt(logic.transform, "Prompt_Target"));
            Assign(room, "_respawnPoint", respawn.transform);
            AssignVector2(room, "_playHalfExtents", s_playHalfExtents);
            Assign(deck, "_tuning", tuning);
            AssignArray(deck, "_sockets", sockets.ToArray());
            AssignArray(deck, "_propellers", propellers);
            Assign(deck, "_machineRoom", machineRoom);
            Assign(deck, "_cargoDrop", cargoDrop.transform);
            AssignArray(deck, "_signs", signs);
            AssignArray(deck, "_levers", levers);
            AssignArray(deck, "_damage", damage);
            AssignArray(deck, "_muzzleFlashes", flashes);
            AssignFloat(room, "_lowestFloor", RearFloor);
        }

        // ---------- main ship ----------

        private static void BuildHull(Transform parent)
        {
            var outline = s_hull.Concat(s_hull.Reverse().Where(p => p.x > 0f).Select(p => new Vector2(-p.x, p.y))).ToArray();
            Floor("SM_MainDeck", parent, outline, "M_Floor");
            // A keel below the deck, so the ship reads as a hull and not as a plate.
            Slab("SM_Keel", parent, outline.Select(p => p * 0.86f).ToArray(), -0.9f, -0.2f, "M_Table", collider: false);

            var stern = new Vector2[20];
            for (var i = 0; i < stern.Length; i++) stern[i] = OnStern(i * 360f / stern.Length);
            Floor("SM_SternDeck", parent, stern, "M_Floor");
            // Open where the propellers are; those close the gap themselves.
            for (var angle = -159f; angle < -22f; angle += 23f) Railing(parent, Flat(OnStern(angle)), Flat(OnStern(angle + 23f)));

            // Railings all around, so thrown tokens stay on board. Only the bridges are open.
            foreach (var side in new[] { -1f, 1f })
            {
                Vector3 Edge(float x, float z) => new Vector3(side * x, 0f, z);
                for (var i = 0; i < 3; i++) Railing(parent, Edge(s_hull[i].x, s_hull[i].y), Edge(s_hull[i + 1].x, s_hull[i + 1].y));
                for (var i = 3; i < 5; i++)
                {
                    var spot = System.Array.Find(s_gondolas, g => g.Side == side && (g.Z > 0f) == (i == 3));
                    RailingWithGap(parent, Edge(s_hull[i].x, s_hull[i].y), Edge(s_hull[i + 1].x, s_hull[i + 1].y), Edge(spot.BridgeStart.x, spot.BridgeStart.y));
                }
                // Cables up to the balloon, which would hang between the camera and the crew and is left out.
                Beam("SM_Cable", parent, Edge(s_hull[2].x, s_hull[2].y), new Vector3(side * 3f, 15f, 10f), 0.05f, "M_Dark");
            }
        }

        private static Vector2 OnStern(float degrees)
        {
            var angle = degrees * Mathf.Deg2Rad;
            return new Vector2(s_stern.x + Mathf.Cos(angle) * SternRadius, s_stern.z + Mathf.Sin(angle) * SternRadius);
        }

        /// <summary>The house in the middle, large enough to go inside one day (closed for now).</summary>
        private static void BuildBoilerHouse(Transform parent)
        {
            const float length = HouseHalfLength * 2f;
            const float back = -length * 0.5f;
            var root = Child("BoilerHouse", parent, Vector3.zero).transform;
            Primitive(PrimitiveType.Cube, "SM_House", root, new Vector3(0f, HouseHeight * 0.5f, 0f), new Vector3(HouseHalfWidth * 2f, HouseHeight, length), Mat("M_Wall"));
            Primitive(PrimitiveType.Cube, "SM_Roof", root, new Vector3(0f, HouseHeight + 0.05f, 0f), new Vector3(HouseHalfWidth * 2f + 0.2f, 0.1f, length + 0.2f), Mat("M_Table"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_Skylight", root, new Vector3(0f, HouseHeight + 0.15f, -1.2f), new Vector3(1.5f, 0.2f, 3.6f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_SkylightGlass", root, new Vector3(0f, HouseHeight + 0.24f, -1.2f), new Vector3(1.2f, 0.06f, 3.3f), Mat("M_Glow"), collider: false);
            Primitive(PrimitiveType.Cylinder, "SM_Chimney", root, new Vector3(0f, HouseHeight + 0.6f, 2.6f), new Vector3(1.2f, 0.6f, 1.2f), Mat("M_Dark"), collider: false);
            Primitive(PrimitiveType.Cylinder, "SM_ChimneyRing", root, new Vector3(0f, HouseHeight + 1.15f, 2.6f), new Vector3(1.4f, 0.07f, 1.4f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_DoorFrame", root, new Vector3(0f, 0.72f, back), new Vector3(1.2f, 1.44f, 0.08f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_Door", root, new Vector3(0f, 0.67f, back - 0.03f), new Vector3(1f, 1.34f, 0.08f), Mat("M_Table"), collider: false);
            foreach (var x in new[] { -1.4f, 1.4f })
            {
                Beam("SM_Pipe", root, new Vector3(x, HouseHeight + 0.2f, back + 0.4f), new Vector3(x, HouseHeight + 0.2f, 3.6f), 0.2f, "M_Brass");
                Primitive(PrimitiveType.Cube, "SM_FurnaceWindow", root, new Vector3(x, 0.85f, back), new Vector3(0.8f, 0.5f, 0.06f), Mat("M_Glow"), collider: false);
            }
        }

        /// <summary>The door towards the stern takes batteries in.</summary>
        private static MachineRoom BuildMachineRoomDoor(Transform parent)
        {
            var root = Child("MachineRoom", parent, new Vector3(0f, 0f, -HouseHalfLength));
            Primitive(PrimitiveType.Cube, "SM_BatteryLamp", root.transform, new Vector3(0f, 1.5f, -HouseHalfLength - 0.06f), new Vector3(0.5f, 0.14f, 0.1f), Mat("M_Battery"), collider: false);
            var sign = Label("Sign", root.transform, new Vector3(0f, HouseHeight + 0.14f, -HouseHalfLength + 0.55f), 0.07f);
            sign.anchor = TextAnchor.MiddleCenter;
            sign.text = "";
            var machineRoom = root.AddComponent<MachineRoom>();
            Wire(machineRoom, "machine_room", new Vector3(0f, 0f, -HouseHalfLength - 0.7f), new Vector3(0f, 1.3f, -HouseHalfLength - 0.7f));
            Assign(machineRoom, "_sign", sign);
            return machineRoom;
        }

        // ---------- propellers ----------

        /// <summary>
        /// Engine with a propeller beside the stern deck, where that meets the main hull. The sockets are in a row
        /// along its inner side; sockets a propeller does not have are covered. Wood and brass, so it is no gun.
        /// </summary>
        private static Propeller BuildPropeller(Transform parent, int index, List<Object> sockets, List<Object> interactables)
        {
            const float shelfTop = NicheHeight;
            const float inner = 2.2f;
            const float shelfWidth = 0.5f;
            const float engineX = 3f;
            const float engineY = 0.45f;
            const float front = -9.2f;
            const float back = -11.5f;
            const float middle = (front + back) * 0.5f;
            const float bladeZ = back - 0.45f;
            var side = index == 0 ? -1f : 1f;
            Vector3 At(float x, float y, float z) => new Vector3(side * x, y, z);

            var root = Child($"Propeller_{index + 1}", parent, At(engineX, engineY, middle)).transform;
            Beam("SM_Engine", root, At(engineX, engineY, front), At(engineX, engineY, back), 0.95f, "M_Ship");
            foreach (var z in new[] { front, middle, back }) Beam("SM_EngineRing", root, At(engineX, engineY, z - 0.06f), At(engineX, engineY, z + 0.06f), 1.05f, "M_Brass");
            Primitive(PrimitiveType.Sphere, "SM_Nose", root, At(engineX, engineY, front), new Vector3(0.95f, 0.95f, 0.8f), Mat("M_Ship"), collider: false);
            Beam("SM_Shaft", root, At(engineX, engineY, back), At(engineX, engineY, bladeZ), 0.2f, "M_Dark");
            Beam("SM_Mount", root, At(1.6f, -0.35f, front - 0.3f), At(engineX, engineY - 0.3f, front - 0.3f), 0.18f, "M_Brass");
            Beam("SM_Mount", root, At(1.4f, -0.35f, back + 0.3f), At(engineX, engineY - 0.3f, back + 0.3f), 0.18f, "M_Brass");
            Primitive(PrimitiveType.Cube, "SM_Shelf", root, At(inner + shelfWidth * 0.5f, shelfTop * 0.5f - 0.1f, middle), new Vector3(shelfWidth, shelfTop + 0.2f, front - back), Mat("M_Table"));
            // Upright, so a thrown token falls back onto the shelf or the deck.
            Child("Blocker", root, At(inner + shelfWidth + 0.4f, 0.4f, middle)).AddComponent<BoxCollider>().size = new Vector3(0.8f, 1.2f, front - back);

            var blades = Child("Blades", root, At(engineX, engineY, bladeZ));
            for (var i = 0; i < 3; i++)
            {
                var turn = Quaternion.Euler(0f, 0f, i * 120f);
                var blade = Primitive(PrimitiveType.Cube, "SM_Blade", blades.transform, blades.transform.position + turn * Vector3.up * 0.52f, new Vector3(0.26f, 0.95f, 0.07f), Mat("M_Brass"), collider: false);
                blade.transform.rotation = turn * Quaternion.Euler(0f, 25f, 0f);
            }
            Primitive(PrimitiveType.Sphere, "SM_Hub", blades.transform, blades.transform.position, Vector3.one * 0.32f, Mat("M_Vending"), collider: false);

            for (var i = 0; i < Loadout.MaxPropellerSockets; i++)
            {
                var z = middle + ((Loadout.MaxPropellerSockets - 1) * 0.5f - i) * SocketSpacing;
                var center = At(inner + shelfWidth * 0.5f, shelfTop, z);
                var cover = Primitive(PrimitiveType.Cube, "SM_Cover", root, center + Vector3.up * 0.05f, new Vector3(shelfWidth, 0.1f, SocketSpacing), Mat("M_Ship"), collider: false);
                var socket = Child($"Socket_{i + 1}", root, center);
                Primitive(PrimitiveType.Cube, "SM_Socket", socket.transform, center + Vector3.up * 0.02f, new Vector3(0.4f, 0.05f, 0.42f), Mat("M_Brass"), collider: false);
                var face = BuildTokenFace(socket.transform, center + Vector3.up * 0.22f, 0.36f);
                var logic = socket.AddComponent<TokenSocket>();
                // On the round deck, just inside its edge.
                const float reach = SternRadius - 0.55f;
                var fromMiddle = z - s_stern.z;
                Wire(logic, $"propeller_{index}_{i}", At(Mathf.Sqrt(reach * reach - fromMiddle * fromMiddle), 0f, z), center + Vector3.up * 0.75f);
                AssignInt(logic, "_slot", Loadout.MaxSlots + index);
                AssignInt(logic, "_socket", i);
                Assign(logic, "_face", face);
                Assign(logic, "_closedHull", cover);
                cover.SetActive(false);
                sockets.Add(logic);
                interactables.Add(logic);
            }

            var sign = Label("Sign", root, At(engineX + 1.9f, 0f, middle + 0.4f), 0.055f);
            sign.anchor = TextAnchor.UpperCenter;
            sign.text = "";
            var propeller = root.gameObject.AddComponent<Propeller>();
            Assign(propeller, "_blades", blades.transform);
            Assign(propeller, "_sign", sign);
            return propeller;
        }

        // ---------- gondolas ----------

        /// <summary>
        /// Bridge, catwalk and gun of one slot; the niche is its loading chamber. The gun is made of one slice per socket, each in two
        /// versions: carved out (with the socket) and closed hull.
        /// </summary>
        private static (TextMesh sign, GameObject lever, GameObject damage, GameObject flash) BuildGondola(Transform root, int slot, GondolaSpot spot, List<Object> sockets, List<Object> interactables)
        {
            BuildBridge(root, spot);
            // A maintenance access, not a place to stroll: a narrow iron catwalk without railing. The toe board
            // is low enough to step over and stops thrown tokens from sliding off.
            var length = CatwalkHalfLength * 2f;
            Primitive(PrimitiveType.Cube, "SM_Catwalk", root, spot.At(spot.Inner + CatwalkWidth * 0.5f + 0.05f, -0.06f, spot.Z), new Vector3(CatwalkWidth + 0.1f, 0.12f, length), Mat("M_Iron"));
            Vector3 Edge(float distanceOut, float z) => spot.At(distanceOut, 0f, z);
            var bridgeHalf = BridgeWidth * 0.5f + 0.05f;
            ToeBoard(root, Edge(spot.Inner, spot.Z - CatwalkHalfLength), Edge(spot.Inner, spot.BridgeEnd.y - bridgeHalf));
            ToeBoard(root, Edge(spot.Inner, spot.BridgeEnd.y + bridgeHalf), Edge(spot.Inner, spot.Z + CatwalkHalfLength));
            foreach (var end in new[] { -1f, 1f })
                ToeBoard(root, Edge(spot.Inner, spot.Z + end * CatwalkHalfLength), Edge(spot.Outer, spot.Z + end * CatwalkHalfLength));

            const float nicheHalf = SocketSpacing * Loadout.MaxSockets * 0.5f;
            const float podHalf = nicheHalf + 0.15f;
            var podX = spot.Outer + PodRadius;
            var section = new Vector2[24];
            for (var i = 0; i < section.Length; i++)
            {
                var angle = i * Mathf.PI * 2f / section.Length;
                section[i] = new Vector2(spot.Side * (podX + Mathf.Cos(angle) * PodRadius), spot.Floor + PodCenterY + Mathf.Sin(angle) * PodRadius);
            }
            var below = Clip(section, p => spot.Floor + NicheHeight - p.y);
            var behind = Clip(Clip(section, p => p.y - spot.Floor - NicheHeight), p => spot.Side * p.x - (spot.Outer + NicheDepth));

            foreach (var end in new[] { -1f, 1f })
            {
                Slice("SM_PodEnd", root, section, spot.Z + end * nicheHalf, spot.Z + end * podHalf, "M_Gun");
                Hoop(spot.Z + end * (podHalf - 0.08f), PodRadius + 0.05f, 0.14f);
            }

            // One big gun: a barrel that gets thinner towards the bow, a breech with a knob at the other end.
            void Hoop(float z, float radius, float length) => Beam("SM_Hoop", root, spot.At(podX, PodCenterY, z - length * 0.5f), spot.At(podX, PodCenterY, z + length * 0.5f), radius * 2f, "M_Brass");
            void Barrel(float from, float to, float radius, string material) =>
                Beam("SM_Barrel", root, spot.At(podX, PodCenterY, spot.Z + podHalf + from), spot.At(podX, PodCenterY, spot.Z + podHalf + to), radius * 2f, material);
            Barrel(0f, 0.7f, 0.45f, "M_Gun");
            Hoop(spot.Z + podHalf + 0.7f, 0.47f, 0.12f);
            Barrel(0.7f, 1.8f, 0.31f, "M_Gun");
            Hoop(spot.Z + podHalf + 1.8f, 0.4f, 0.2f);
            Barrel(1.88f, 1.92f, 0.24f, "M_Dark");
            Primitive(PrimitiveType.Sphere, "SM_Breech", root, spot.At(podX, PodCenterY, spot.Z - podHalf), new Vector3(1.05f, 1.05f, 0.5f), Mat("M_Gun"), collider: false);
            Primitive(PrimitiveType.Sphere, "SM_BreechKnob", root, spot.At(podX, PodCenterY, spot.Z - podHalf - 0.32f), Vector3.one * 0.32f, Mat("M_Brass"), collider: false);
            var flash = Primitive(PrimitiveType.Sphere, "MuzzleFlash", root, spot.At(podX, PodCenterY, spot.Z + podHalf + 2.2f), new Vector3(0.7f, 0.7f, 1f), Mat("M_Trail"), collider: false);
            flash.SetActive(false);
            if (spot.Floor < 0f) BuildCatchNet(root, spot, nicheHalf);

            // Plain boxes with an upright side: under a round hull, tokens on the catwalk would get wedged.
            const float gunTop = PodCenterY + PodRadius;
            Blocker(root, spot, 0f, PodRadius * 2f, -0.3f, NicheHeight, spot.Z - podHalf - 0.3f, spot.Z + podHalf + 0.8f);
            Blocker(root, spot, NicheDepth, PodRadius * 2f, NicheHeight, gunTop, spot.Z - podHalf, spot.Z + podHalf);

            for (var i = 0; i < Loadout.MaxSockets; i++)
            {
                // Socket 0 is at the bow end: sequences read from top to bottom on the screen.
                var z = spot.Z + nicheHalf - (i + 0.5f) * SocketSpacing;
                var from = z - SocketSpacing * 0.5f;
                var to = z + SocketSpacing * 0.5f;
                var closed = Child($"ClosedHull_{i + 1}", root, spot.At(podX, PodCenterY, z));
                Slice("SM_Hull", closed.transform, section, from, to, "M_Gun");
                Blocker(closed.transform, spot, 0f, NicheDepth, NicheHeight, gunTop, from, to);

                var center = spot.At(spot.Outer + NicheDepth * 0.5f, NicheHeight, z);
                var socket = Child($"Socket_{slot + 1}_{i + 1}", root, center);
                Slice("SM_NicheFloor", socket.transform, below, from, to, "M_Table");
                Slice("SM_NicheBack", socket.transform, behind, from, to, "M_Gun");
                Primitive(PrimitiveType.Cube, "SM_Socket", socket.transform, center + Vector3.up * 0.02f, new Vector3(0.4f, 0.05f, 0.42f), Mat("M_Brass"), collider: false);
                var face = BuildTokenFace(socket.transform, center + Vector3.up * 0.22f, 0.36f);
                var logic = socket.AddComponent<TokenSocket>();
                Wire(logic, $"socket_{slot}_{i}", spot.At(spot.Outer - 0.5f, 0f, z), center + Vector3.up * 0.75f);
                AssignInt(logic, "_slot", slot);
                AssignInt(logic, "_socket", i);
                Assign(logic, "_face", face);
                Assign(logic, "_closedHull", closed);
                closed.SetActive(false);
                sockets.Add(logic);
                interactables.Add(logic);
            }

            var post = spot.At(spot.Outer - 0.15f, 0f, spot.Z + CatwalkHalfLength - 0.12f);
            var lever = Child($"TriggerSwitch_{slot + 1}", root, post);
            Primitive(PrimitiveType.Cylinder, "SM_SwitchPost", lever.transform, post + Vector3.up * 0.35f, new Vector3(0.2f, 0.35f, 0.2f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Sphere, "SM_SwitchKnob", lever.transform, post + Vector3.up * 0.8f, Vector3.one * 0.28f, Mat("M_Vending"), collider: false);
            var trigger = lever.AddComponent<TriggerSwitch>();
            Wire(trigger, $"switch_{slot}", spot.At(spot.Outer - 0.5f, 0f, spot.Z + CatwalkHalfLength - 0.25f), post + Vector3.up * 1.1f);
            Assign(trigger, "_promptText", "Change trigger");
            AssignInt(trigger, "_slot", slot);
            interactables.Add(trigger);

            var sign = Label("Sign", root, spot.At(podX - 0.4f, 0f, spot.Z - podHalf - 0.6f), 0.055f);
            sign.anchor = TextAnchor.UpperCenter;
            sign.text = "";
            return (sign, lever, BuildDamage(root, spot, podX), flash);
        }

        /// <summary>Collider of the gun: from/to are measured from the edge of the catwalk, bottom/top from its floor.</summary>
        private static void Blocker(Transform parent, GondolaSpot spot, float from, float to, float bottom, float top, float fromZ, float toZ)
        {
            var center = spot.At(spot.Outer + (from + to) * 0.5f, (bottom + top) * 0.5f, (fromZ + toZ) * 0.5f);
            Child("Blocker", parent, center).AddComponent<BoxCollider>().size = new Vector3(to - from, top - bottom, toZ - fromZ);
        }

        /// <summary>A throw from the main deck arrives above a lower gun: a net behind the niche stops it.</summary>
        private static void BuildCatchNet(Transform parent, GondolaSpot spot, float halfLength)
        {
            const float bottom = 0.75f;
            const float top = 2.2f;
            var x = spot.Outer + NicheDepth + 0.05f;
            var root = Child("CatchNet", parent, spot.At(x, 0f, spot.Z));
            var blocker = root.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0f, (top + bottom) * 0.5f, 0f);
            blocker.size = new Vector3(0.1f, top - bottom, halfLength * 2f);
            for (var i = 0; i <= 8; i++)
            {
                var z = spot.Z + (i / 4f - 1f) * halfLength;
                Beam("SM_NetRope", root.transform, spot.At(x, bottom, z), spot.At(x, top, z), i % 8 == 0 ? 0.12f : 0.04f, i % 8 == 0 ? "M_Brass" : "M_Zone");
            }
            for (var y = 1.21f; y < top + 0.1f; y += 0.33f)
                Beam("SM_NetRope", root.transform, spot.At(x, y, spot.Z - halfLength), spot.At(x, y, spot.Z + halfLength), 0.04f, "M_Zone");
        }

        /// <summary>Shown while the gondola is out of order: a scorched hull with planks nailed over the niche.</summary>
        private static GameObject BuildDamage(Transform parent, GondolaSpot spot, float podX)
        {
            var root = Child("OutOfOrder", parent, spot.At(podX, PodCenterY, spot.Z));
            Primitive(PrimitiveType.Sphere, "SM_Scorch", root.transform, spot.At(podX - 0.2f, PodCenterY + 0.22f, spot.Z), new Vector3(0.85f, 0.8f, 2.3f), Mat("M_Dark"), collider: false);
            for (var i = 0; i < 4; i++)
            {
                var plank = Primitive(PrimitiveType.Cube, "SM_Plank", root.transform, spot.At(podX - 0.2f, PodCenterY + 0.64f, spot.Z + (i - 1.5f) * 0.55f), new Vector3(1.15f, 0.07f, 0.26f), Mat("M_Prop"), collider: false);
                plank.transform.rotation = Quaternion.Euler(0f, i % 2 == 0 ? 14f : -11f, spot.Side * -12f);
            }
            root.SetActive(false);
            return root;
        }

        /// <summary>Walkway with struts below it: a level piece at the hull, then straight or down to the catwalk.</summary>
        private static void BuildBridge(Transform parent, GondolaSpot spot)
        {
            const float landing = 0.4f;
            var a = new Vector3(spot.Side * spot.BridgeStart.x, 0f, spot.BridgeStart.y);
            var b = spot.At(spot.BridgeEnd.x, 0f, spot.BridgeEnd.y);
            var level = Vector3.ProjectOnPlane(b - a, Vector3.up).normalized;
            var across = Vector3.Cross(Vector3.up, level);
            var hullPiece = Primitive(PrimitiveType.Cube, "SM_BridgeLanding", parent, a + Vector3.down * 0.11f, new Vector3(BridgeWidth, 0.2f, landing * 2f), Mat("M_Iron"));
            hullPiece.transform.rotation = Quaternion.LookRotation(level);
            var top = a + level * landing;
            var along = (b - top).normalized;
            const float overlap = 0.15f;
            var bridge = Primitive(PrimitiveType.Cube, "SM_Bridge", parent, (top + b) * 0.5f + Vector3.down * 0.11f,
                new Vector3(BridgeWidth, 0.2f, (b - top).magnitude + overlap * 2f), Mat("M_Iron"));
            bridge.transform.rotation = Quaternion.LookRotation(along);
            foreach (var side in new[] { -1f, 1f })
            {
                var offset = across * (side * (BridgeWidth * 0.5f + 0.2f)) + Vector3.down * 0.35f;
                Beam("SM_Strut", parent, a + offset - level * 0.4f, b + offset + level * 0.3f, 0.12f, "M_Brass");
            }
        }

        private static TokenCrate BuildCrate(Transform parent, AbilityLibrary library, char symbol, Vector3 position, float outward)
        {
            var root = Child($"Crate_{symbol}", parent, position);
            Primitive(PrimitiveType.Cube, "SM_Crate", root.transform, position + new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.6f, 0.9f), Mat("M_Prop"));
            var face = BuildTokenFace(root.transform, position + new Vector3(outward * 0.05f, 0.85f, 0f), 0.42f);
            var crate = root.AddComponent<TokenCrate>();
            Wire(crate, $"crate_{symbol}", position + new Vector3(outward * 0.85f, 0f, 0f), position + new Vector3(outward * 0.3f, 1.25f, 0f));
            AssignInt(crate, "_token", symbol);
            Assign(crate, "_face", face);
            Assign(crate, "_library", library);
            return crate;
        }

        // ---------- shapes ----------

        private static Vector3 Flat(Vector2 point) => new Vector3(point.x, 0f, point.y);

        /// <summary>Railing along an edge that leaves the width of a bridge open around <paramref name="gap"/>.</summary>
        private static void RailingWithGap(Transform parent, Vector3 from, Vector3 to, Vector3 gap)
        {
            var half = (to - from).normalized * (BridgeWidth * 0.5f + 0.05f);
            Railing(parent, from, gap - half);
            Railing(parent, gap + half, to);
        }

        private static void Railing(Transform parent, Vector3 from, Vector3 to)
        {
            var rail = Primitive(PrimitiveType.Cube, "SM_Railing", parent, (from + to) * 0.5f + Vector3.up * (RailHeight * 0.5f),
                new Vector3(0.1f, RailHeight, (to - from).magnitude + 0.05f), Mat("M_Wall"));
            rail.transform.rotation = Quaternion.LookRotation(to - from);
            Beam("SM_RailingTop", parent, from + Vector3.up * RailHeight, to + Vector3.up * RailHeight, 0.12f, "M_Brass");
        }

        private static void ToeBoard(Transform parent, Vector3 from, Vector3 to)
        {
            const float height = 0.12f;
            var board = Primitive(PrimitiveType.Cube, "SM_ToeBoard", parent, (from + to) * 0.5f + Vector3.up * (height * 0.5f), new Vector3(0.06f, height, (to - from).magnitude), Mat("M_Brass"));
            board.transform.rotation = Quaternion.LookRotation(to - from);
        }

        /// <summary>A round bar between two points, without collider.</summary>
        private static void Beam(string name, Transform parent, Vector3 from, Vector3 to, float thickness, string material)
        {
            var beam = Primitive(PrimitiveType.Cylinder, name, parent, (from + to) * 0.5f, new Vector3(thickness, (to - from).magnitude * 0.5f, thickness), Mat(material), collider: false);
            beam.transform.rotation = Quaternion.FromToRotation(Vector3.up, to - from);
        }

        private static void Floor(string name, Transform parent, Vector2[] outline, string material) => Slab(name, parent, outline, -0.2f, 0f, material);

        /// <summary>A convex outline (x, z) with a thickness.</summary>
        private static void Slab(string name, Transform parent, Vector2[] outline, float bottom, float top, string material, bool collider = true) =>
            Prism(name, parent, outline, (p, t) => new Vector3(p.x, Mathf.Lerp(bottom, top, t), p.y), material, collider);

        /// <summary>A convex cross-section (x, y) stretched along Z.</summary>
        private static void Slice(string name, Transform parent, Vector2[] section, float fromZ, float toZ, string material) =>
            Prism(name, parent, section, (p, t) => new Vector3(p.x, p.y, Mathf.Lerp(fromZ, toZ, t)), material, collider: false);

        private static void Prism(string name, Transform parent, Vector2[] outline, System.Func<Vector2, float, Vector3> place, string material, bool collider)
        {
            var near = outline.Select(p => place(p, 0f)).ToArray();
            var far = outline.Select(p => place(p, 1f)).ToArray();
            var center = near.Concat(far).Aggregate(Vector3.zero, (sum, p) => sum + p) / (outline.Length * 2);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            void Face(params Vector3[] corners)
            {
                var normal = Vector3.zero;
                for (var i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
                if (Vector3.Dot(normal, corners[0] - center) < 0f) System.Array.Reverse(corners);
                var first = vertices.Count;
                vertices.AddRange(corners.Select(c => c - center));
                for (var i = 1; i < corners.Length - 1; i++) triangles.AddRange(new[] { first, first + i, first + i + 1 });
            }

            Face(near.ToArray());
            Face(far.ToArray());
            for (var i = 0; i < outline.Length; i++)
            {
                var next = (i + 1) % outline.Length;
                Face(near[i], near[next], far[next], far[i]);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = Child(name, parent, center);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(material);
            if (!collider) return;
            var hull = go.AddComponent<MeshCollider>();
            hull.convex = true;
            hull.sharedMesh = mesh;
        }

        /// <summary>The part of a convex outline where <paramref name="inside"/> (a linear function) is positive.</summary>
        private static Vector2[] Clip(Vector2[] outline, System.Func<Vector2, float> inside)
        {
            var result = new List<Vector2>();
            for (var i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                var atA = inside(a);
                var atB = inside(b);
                if (atA >= 0f) result.Add(a);
                if (atA * atB < 0f) result.Add(Vector2.Lerp(a, b, atA / (atA - atB)));
            }
            return result.ToArray();
        }

        // ---------- wiring ----------

        private static void Wire(Interactable interactable, string id, Vector3 anchor, Vector3 prompt)
        {
            Assign(interactable, "_interactionId", id);
            Assign(interactable, "_anchor", Child("Anchor", interactable.transform, anchor).transform);
            Assign(interactable, "_promptPoint", Child("PromptPoint", interactable.transform, prompt).transform);
        }

        private static void AssignInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignVector2(Object target, string field, Vector2 value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).vector2Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
