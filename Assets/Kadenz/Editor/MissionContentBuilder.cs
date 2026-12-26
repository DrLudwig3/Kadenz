using System.Collections.Generic;
using Kadenz.Content;
using Kadenz.Core.Sequences;
using Kadenz.Hub;
using Kadenz.Net;
using Kadenz.Pilot;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Kadenz.Editor
{
    /// <summary>
    /// Mission part of the content: token prefab and the airship scene with the engineering deck, the pilot's
    /// field and the ground below both.
    /// </summary>
    public static partial class ContentBuilder
    {
        public const string PilotFieldLayerName = "PilotField";
        public const string GroundLayerName = "Ground";
        public const string TokenPrefabPath = PrefabDir + "/PF_Token.prefab";

        // Engineering deck: two platforms joined by three bridges, one rack on each bridge.
        private const float PlatformInner = 4.6f;
        private const float PlatformOuter = 7.2f;
        private const float DeckHalfDepth = 4.1f;
        private const float BridgeWidth = 1.5f;
        private const float SocketSpacing = 0.83f;
        private static readonly float[] s_bridgeZ = { 2.8f, 0f, -2.8f };

        private const float GroundY = -12f;

        private static void BuildMissionMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material(lit, "M_Ground", new Color(0.36f, 0.42f, 0.24f));
            Material(lit, "M_Ship", new Color(0.80f, 0.70f, 0.50f));
            Material(lit, "M_Drifter", new Color(0.45f, 0.30f, 0.55f));
            Material(lit, "M_Shooter", new Color(0.70f, 0.22f, 0.30f));
            Material(lit, "M_Rammer", new Color(0.25f, 0.25f, 0.32f));
            var shield = Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"), "M_Shield", new Color(0.4f, 0.75f, 1f, 0.35f));
            MakeTransparent(shield);
        }

        // ---------- token ----------

        /// <summary>A coloured block with a letter; <paramref name="size"/> is the edge length.</summary>
        private static TokenFace BuildTokenFace(Transform parent, Vector3 center, float size)
        {
            var holder = Child("TokenFace", parent, center);
            var root = Child("Root", holder.transform, center);
            var block = Primitive(PrimitiveType.Cube, "SM_Token", root.transform, center, Vector3.one * size, Mat("M_Zone"), collider: false);
            var letter = Label("Letter", root.transform, center + Vector3.up * (size * 0.5f), size * 0.24f);
            letter.anchor = TextAnchor.MiddleCenter;
            letter.color = new Color(0.1f, 0.08f, 0.06f);
            letter.text = "";

            var face = holder.AddComponent<TokenFace>();
            Assign(face, "_root", root);
            Assign(face, "_block", block.GetComponent<Renderer>());
            Assign(face, "_letter", letter);
            return face;
        }

        /// <summary>A loose token: carried, dropped, thrown and caught like a can.</summary>
        private static GameObject BuildTokenPrefab(MissionTuning tuning)
        {
            const float size = 0.32f;
            var (root, prop, collider, visual) = SmallPropRoot("PF_Token", size * 0.55f, size, 0.4f);
            var face = BuildTokenFace(visual.transform, new Vector3(0f, size * 0.5f, 0f), size);
            AddCanParts(root, prop, collider, visual);
            var token = root.AddComponent<CrewToken>();
            Assign(token, "_face", face);
            Assign(token, "_library", tuning.Library);
            return SavePrefab(root, TokenPrefabPath);
        }

        // ---------- scene ----------

        private static void BuildMissionScene(MissionTuning tuning)
        {
            var pilotLayer = EnsureLayer(PilotFieldLayerName);
            var groundLayer = EnsureLayer(GroundLayerName);
            var scene = NewScene();
            Sun();

            var root = new GameObject("Mission");
            // Sits a little behind the middle of the field, so the slot display does not cover the ship.
            var pilotCamera = Camera(new Vector3(0f, 16.5f, -0.9f), Quaternion.Euler(90f, 0f, 0f));
            pilotCamera.name = "Pilot Camera";
            pilotCamera.cullingMask = (1 << pilotLayer) | (1 << groundLayer);
            var deckCamera = Camera(new Vector3(0f, 14.2f, -10.2f), Quaternion.Euler(55f, 0f, 0f));
            deckCamera.name = "Deck Camera";
            deckCamera.cullingMask = ~(1 << pilotLayer);
            foreach (var cam in new[] { pilotCamera, deckCamera })
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.62f, 0.66f, 0.62f);
            }

            var terrain = BuildGround(root.transform, groundLayer);
            var field = BuildField(root.transform, pilotLayer);
            BuildDeck(tuning);

            var input = root.AddComponent<PilotInputReader>();
            Assign(input, "_actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(ProjectAssets.InputActionsPath));
            var view = root.AddComponent<MissionView>();
            Assign(view, "_pilotCamera", pilotCamera);
            Assign(view, "_deckCamera", deckCamera);
            Assign(view, "_input", input);
            Assign(view, "_field", field);
            Assign(view, "_terrain", terrain);
            Save(scene, MissionScenePath);
        }

        private static TerrainView BuildGround(Transform parent, int layer)
        {
            var ground = Child("Ground", parent, new Vector3(0f, GroundY, 0f));
            ground.layer = layer;
            Primitive(PrimitiveType.Cube, "SM_Ground", ground.transform, new Vector3(0f, GroundY - 0.5f, 15f), new Vector3(140f, 1f, 120f), Mat("M_Ground"), collider: false);
            var terrain = ground.AddComponent<TerrainView>();
            Assign(terrain, "_box", MeshOf(PrimitiveType.Cube));
            Assign(terrain, "_ball", MeshOf(PrimitiveType.Sphere));
            Assign(terrain, "_material", Mat("M_Zone"));
            return terrain;
        }

        private static Mesh MeshOf(PrimitiveType type)
        {
            var template = GameObject.CreatePrimitive(type);
            var mesh = template.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(template);
            return mesh;
        }

        // ---------- pilot's field ----------

        private static FieldView BuildField(Transform parent, int layer)
        {
            var field = Child("PilotField", parent, Vector3.zero);
            field.layer = layer;
            var view = field.AddComponent<FieldView>();

            var ship = Child("Ship", field.transform, Vector3.zero);
            var look = Child("Visual", ship.transform, Vector3.zero);
            var hull = Primitive(PrimitiveType.Capsule, "SM_Hull", look.transform, Vector3.zero, new Vector3(0.6f, 0.75f, 0.5f), Mat("M_Ship"), collider: false);
            hull.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Primitive(PrimitiveType.Cube, "SM_Wing", look.transform, new Vector3(0f, 0f, -0.1f), new Vector3(1.7f, 0.08f, 0.35f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_Tail", look.transform, new Vector3(0f, 0.05f, -0.65f), new Vector3(0.7f, 0.08f, 0.22f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Sphere, "SM_Cockpit", look.transform, new Vector3(0f, 0.22f, 0.25f), new Vector3(0.28f, 0.2f, 0.4f), Mat("M_Dark"), collider: false);
            var shield = Primitive(PrimitiveType.Sphere, "SM_Shield", ship.transform, Vector3.zero, Vector3.one * 2f, Mat("M_Shield"), collider: false);

            // Templates have a diameter of 1; the view scales them to the simulated size.
            var drifter = Template("Enemy_Drifter", field.transform);
            Primitive(PrimitiveType.Sphere, "SM_Body", drifter, Vector3.zero, Vector3.one, Mat("M_Drifter"), collider: false);
            Primitive(PrimitiveType.Cylinder, "SM_Ring", drifter, Vector3.zero, new Vector3(1.25f, 0.06f, 1.25f), Mat("M_Brass"), collider: false);
            var shooter = Template("Enemy_Shooter", field.transform);
            Primitive(PrimitiveType.Cube, "SM_Body", shooter, Vector3.zero, new Vector3(1f, 0.6f, 0.7f), Mat("M_Shooter"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_Barrel", shooter, new Vector3(0f, 0.1f, -0.5f), new Vector3(0.2f, 0.2f, 0.6f), Mat("M_Dark"), collider: false);
            var rammer = Template("Enemy_Rammer", field.transform);
            var body = Primitive(PrimitiveType.Cube, "SM_Body", rammer, Vector3.zero, new Vector3(0.75f, 0.5f, 0.75f), Mat("M_Rammer"), collider: false);
            body.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Primitive(PrimitiveType.Sphere, "SM_Eye", rammer, new Vector3(0f, 0.25f, -0.25f), Vector3.one * 0.3f, Mat("M_Vending"), collider: false);

            var shot = Template("Shot", field.transform);
            Primitive(PrimitiveType.Sphere, "SM_Shot", shot, Vector3.zero, Vector3.one, Mat("M_Trail"), collider: false);
            var blast = Template("Blast", field.transform);
            Primitive(PrimitiveType.Sphere, "SM_Blast", blast, Vector3.zero, Vector3.one, Mat("M_Trail"), collider: false);

            foreach (var renderer in field.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var template in new[] { drifter, shooter, rammer, shot, blast }) template.gameObject.SetActive(false);

            Assign(view, "_ship", ship.transform);
            Assign(view, "_shipLook", look);
            Assign(view, "_shield", shield);
            AssignArray(view, "_enemyTemplates", new Object[] { drifter.gameObject, shooter.gameObject, rammer.gameObject });
            Assign(view, "_shotTemplate", shot.gameObject);
            Assign(view, "_blastTemplate", blast.gameObject);
            return view;
        }

        private static Transform Template(string name, Transform parent) => Child(name, parent, Vector3.zero).transform;

        // ---------- engineering deck ----------

        private static void BuildDeck(MissionTuning tuning)
        {
            var greybox = new GameObject("Greybox_Deck").transform;
            const float platformWidth = PlatformOuter - PlatformInner;
            const float platformX = (PlatformOuter + PlatformInner) * 0.5f;
            foreach (var side in new[] { -1f, 1f })
            {
                var name = side < 0f ? "West" : "East";
                Primitive(PrimitiveType.Cube, $"SM_Platform_{name}", greybox, new Vector3(side * platformX, -0.1f, 0f),
                    new Vector3(platformWidth, 0.2f, DeckHalfDepth * 2f), Mat("M_Floor"));
                // Behind the crates there is a railing; every other edge is open.
                Primitive(PrimitiveType.Cube, $"SM_Railing_{name}", greybox, new Vector3(side * (PlatformOuter + 0.05f), 0.3f, 0f),
                    new Vector3(0.1f, 0.6f, DeckHalfDepth * 2f), Mat("M_Wall"));
            }
            for (var i = 0; i < s_bridgeZ.Length; i++)
            {
                Primitive(PrimitiveType.Cube, $"SM_Bridge_{i + 1}", greybox, new Vector3(0f, -0.1f, s_bridgeZ[i]),
                    new Vector3(PlatformInner * 2f, 0.2f, BridgeWidth), Mat("M_Floor"));
                Primitive(PrimitiveType.Cube, $"SM_BridgeTrim_{i + 1}", greybox, new Vector3(0f, 0.01f, s_bridgeZ[i] - BridgeWidth * 0.5f + 0.05f),
                    new Vector3(PlatformInner * 2f, 0.02f, 0.1f), Mat("M_Brass"), collider: false);
            }

            var logic = new GameObject("EngineeringDeck");
            var room = logic.AddComponent<CrewRoom>();
            var deck = logic.AddComponent<EngineeringDeck>();
            var interactables = new List<Object>();
            var sockets = new List<Object>();
            var signs = new Object[Loadout.SlotCount];

            for (var slot = 0; slot < Loadout.SlotCount; slot++) signs[slot] = BuildRack(logic.transform, slot, sockets, interactables);

            // Neutral tokens and attack on the left, the special ones on the right: building means walking.
            var tokens = tuning.Library.Tokens;
            for (var i = 0; i < tokens.Length; i++)
            {
                var side = i < 4 ? -1f : 1f;
                var z = 3f - i % 4 * 2f;
                interactables.Add(BuildCrate(logic.transform, tuning.Library, tokens[i].Symbol, new Vector3(side * (PlatformOuter - 0.45f), 0f, z), -side));
            }

            var spawnRoot = Child("SpawnPoints", logic.transform, Vector3.zero).transform;
            var spawns = new Object[4];
            for (var i = 0; i < spawns.Length; i++)
            {
                var spawn = Child($"Spawn_{i + 1:00}", spawnRoot, new Vector3(i % 2 == 0 ? -5.4f : 5.4f, 0f, i < 2 ? -1f : 1f));
                spawn.transform.rotation = Quaternion.Euler(0f, i % 2 == 0 ? 90f : -90f, 0f);
                spawns[i] = spawn.transform;
            }

            var respawn = Child("Anchor_Respawn", logic.transform, new Vector3(5.4f, 0f, 0f));
            respawn.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            AssignArray(room, "_zones", new Object[0]);
            AssignArray(room, "_spawnPoints", spawns);
            AssignArray(room, "_interactables", interactables.ToArray());
            AssignArray(room, "_props", new Object[0]);
            Assign(room, "_targetPrompt", BuildPrompt(logic.transform, "Prompt_Target"));
            Assign(room, "_respawnPoint", respawn.transform);
            Assign(deck, "_tuning", tuning);
            AssignArray(deck, "_sockets", sockets.ToArray());
            AssignArray(deck, "_signs", signs);
        }

        /// <summary>One slot of the ship: a row of sockets along the far side of its bridge, a trigger switch and a sign.</summary>
        private static TextMesh BuildRack(Transform parent, int slot, List<Object> sockets, List<Object> interactables)
        {
            const float height = 0.55f;
            var bridgeZ = s_bridgeZ[slot];
            var rackZ = bridgeZ + BridgeWidth * 0.5f + 0.1f;
            var rack = Child($"Rack_{slot + 1}", parent, new Vector3(0f, 0f, rackZ));
            const float length = SocketSpacing * Loadout.SocketCount + 0.2f;
            Primitive(PrimitiveType.Cube, "SM_Rack", rack.transform, new Vector3(0f, height * 0.5f, rackZ), new Vector3(length, height, 0.5f), Mat("M_Table"));

            for (var i = 0; i < Loadout.SocketCount; i++)
            {
                var x = (i - (Loadout.SocketCount - 1) * 0.5f) * SocketSpacing;
                var socket = Child($"Socket_{slot + 1}_{i + 1}", rack.transform, new Vector3(x, 0f, rackZ));
                Primitive(PrimitiveType.Cube, "SM_Socket", socket.transform, new Vector3(x, height + 0.02f, rackZ), new Vector3(0.56f, 0.05f, 0.44f), Mat("M_Brass"), collider: false);
                var face = BuildTokenFace(socket.transform, new Vector3(x, height + 0.25f, rackZ), 0.4f);
                var logic = socket.AddComponent<TokenSocket>();
                // Measured from the middle of the bridge, so the rack on the next bridge is never in reach.
                Wire(logic, $"socket_{slot}_{i}", new Vector3(x, 0f, bridgeZ + 0.25f), new Vector3(x, height + 0.65f, rackZ));
                AssignInt(logic, "_slot", slot);
                AssignInt(logic, "_socket", i);
                Assign(logic, "_face", face);
                sockets.Add(logic);
                interactables.Add(logic);
            }

            var switchX = -length * 0.5f - 0.35f;
            var lever = Child($"TriggerSwitch_{slot + 1}", rack.transform, new Vector3(switchX, 0f, rackZ));
            Primitive(PrimitiveType.Cylinder, "SM_SwitchPost", lever.transform, new Vector3(switchX, 0.35f, rackZ), new Vector3(0.22f, 0.35f, 0.22f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Sphere, "SM_SwitchKnob", lever.transform, new Vector3(switchX, 0.8f, rackZ), Vector3.one * 0.26f, Mat("M_Vending"), collider: false);
            var trigger = lever.AddComponent<TriggerSwitch>();
            Wire(trigger, $"switch_{slot}", new Vector3(switchX, 0f, bridgeZ + 0.25f), new Vector3(switchX, 1.1f, rackZ));
            Assign(trigger, "_promptText", "Change trigger");
            AssignInt(trigger, "_slot", slot);
            interactables.Add(trigger);

            // On the front of the rack: above it are the prompts and name tags.
            var sign = Label("Sign", rack.transform, new Vector3(0f, 0.12f, rackZ - 0.27f), 0.05f);
            sign.text = "";
            return sign;
        }

        private static TokenCrate BuildCrate(Transform parent, AbilityLibrary library, char symbol, Vector3 position, float inward)
        {
            var root = Child($"Crate_{symbol}", parent, position);
            Primitive(PrimitiveType.Cube, "SM_Crate", root.transform, position + new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.6f, 0.9f), Mat("M_Prop"));
            var face = BuildTokenFace(root.transform, position + new Vector3(0f, 0.85f, 0f), 0.42f);
            var crate = root.AddComponent<TokenCrate>();
            Wire(crate, $"crate_{symbol}", position + new Vector3(inward * 0.8f, 0f, 0f), position + new Vector3(inward * 0.3f, 1.25f, 0f));
            AssignInt(crate, "_token", symbol);
            Assign(crate, "_face", face);
            Assign(crate, "_library", library);
            return crate;
        }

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
    }
}
