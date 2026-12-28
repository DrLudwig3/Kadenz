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
    /// Mission part of the content: token and battery prefabs and the airship scene with the engineering deck, the pilot's
    /// field and the ground below both.
    /// </summary>
    public static partial class ContentBuilder
    {
        public const string PilotFieldLayerName = "PilotField";
        public const string GroundLayerName = "Ground";
        public const string TokenPrefabPath = PrefabDir + "/PF_Token.prefab";
        public const string BatteryPrefabPath = PrefabDir + "/PF_Battery.prefab";

        private const float GroundY = -12f;

        private static void BuildMissionMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material(lit, "M_Ground", new Color(0.36f, 0.42f, 0.24f));
            Material(lit, "M_Ship", new Color(0.80f, 0.70f, 0.50f));
            Material(lit, "M_Drifter", new Color(0.45f, 0.30f, 0.55f));
            Material(lit, "M_Shooter", new Color(0.70f, 0.22f, 0.30f));
            Material(lit, "M_Rammer", new Color(0.25f, 0.25f, 0.32f));
            Material(lit, "M_Iron", new Color(0.50f, 0.50f, 0.49f));
            Material(lit, "M_Gun", new Color(0.33f, 0.37f, 0.40f));
            Material(lit, "M_Battery", new Color(0.25f, 0.90f, 0.75f));
            Material(lit, "M_Glow", new Color(1f, 0.55f, 0.15f));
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
            root.AddComponent<LandingBrake>();
            var token = root.AddComponent<CrewToken>();
            Assign(token, "_face", face);
            Assign(token, "_library", tuning.Library);
            return SavePrefab(root, TokenPrefabPath);
        }

        /// <summary>Caught by the pilot, lands on the stern deck: a glowing cell between two brass caps.</summary>
        private static GameObject BuildBatteryPrefab()
        {
            const float radius = 0.2f;
            const float height = 0.5f;
            var (root, prop, collider, visual) = SmallPropRoot("PF_Battery", radius, height, 0.8f);
            void Part(string name, float y, float width, float length, string material) =>
                Primitive(PrimitiveType.Cylinder, name, visual.transform, new Vector3(0f, y, 0f), new Vector3(width, length * 0.5f, width), Mat(material), collider: false);
            Part("SM_Cell", height * 0.5f, radius * 1.7f, height, "M_Battery");
            Part("SM_CapBottom", 0.05f, radius * 2f, 0.1f, "M_Brass");
            Part("SM_CapTop", height - 0.05f, radius * 2f, 0.1f, "M_Brass");
            Part("SM_Pole", height + 0.03f, radius * 0.8f, 0.07f, "M_Dark");
            AddCanParts(root, prop, collider, visual);
            Assign(root.GetComponent<Can>(), "_displayName", "Battery");
            root.AddComponent<LandingBrake>();
            root.AddComponent<CrewBattery>();
            return SavePrefab(root, BatteryPrefabPath);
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
            // Relative to the engineer it follows.
            var deckCamera = Camera(new Vector3(0f, 12.6f, -8.8f), Quaternion.Euler(55f, 0f, 0f));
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

            // A crate below a small balloon, in the colour of the battery the engineers get.
            var cargo = Template("Cargo", field.transform);
            Primitive(PrimitiveType.Cube, "SM_Crate", cargo, Vector3.zero, new Vector3(0.85f, 0.4f, 0.85f), Mat("M_Prop"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_BandX", cargo, new Vector3(0f, 0.01f, 0f), new Vector3(0.9f, 0.42f, 0.14f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_BandZ", cargo, new Vector3(0f, 0.01f, 0f), new Vector3(0.14f, 0.42f, 0.9f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Sphere, "SM_Balloon", cargo, new Vector3(0f, 0.5f, 0f), Vector3.one * 0.6f, Mat("M_Battery"), collider: false);

            foreach (var renderer in field.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var template in new[] { drifter, shooter, rammer, shot, blast, cargo }) template.gameObject.SetActive(false);

            Assign(view, "_ship", ship.transform);
            Assign(view, "_shipLook", look);
            Assign(view, "_shield", shield);
            AssignArray(view, "_enemyTemplates", new Object[] { drifter.gameObject, shooter.gameObject, rammer.gameObject });
            Assign(view, "_shotTemplate", shot.gameObject);
            Assign(view, "_blastTemplate", blast.gameObject);
            Assign(view, "_cargoTemplate", cargo.gameObject);
            return view;
        }

        private static Transform Template(string name, Transform parent) => Child(name, parent, Vector3.zero).transform;
    }
}
