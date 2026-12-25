using System.Collections.Generic;
using System.Linq;
using Kadenz.Core;
using Kadenz.Hub;
using Kadenz.MissionStub;
using Kadenz.Net;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Kadenz.Editor
{
    /// <summary>
    /// Builds slice 0 content (layers, materials, prefabs, greybox scenes, build list) from code.
    /// Each step overwrites what it generated before, so run it again after changing this file.
    /// Art later replaces the visual children through prefab variants, not by editing this builder.
    /// </summary>
    public static class ContentBuilder
    {
        public const string PlayerLayerName = "Player";
        public const string SmallPropLayerName = "SmallProp";

        private const string Root = ProjectAssets.Root;
        private const string MaterialDir = Root + "/Materials";
        private const string PrefabDir = Root + "/Prefabs";
        private const string SceneDir = Root + "/Scenes";

        public const string PlayerPrefabPath = PrefabDir + "/PF_CrewPlayer.prefab";
        public const string SessionPrefabPath = PrefabDir + "/PF_CrewSession.prefab";
        public const string CanPrefabPath = PrefabDir + "/PF_Can.prefab";
        public const string TrashPrefabPath = PrefabDir + "/PF_Trash.prefab";
        public const string NetworkManagerPrefabPath = PrefabDir + "/PF_NetworkManager.prefab";
        public const string BootScenePath = SceneDir + "/" + SceneNames.Boot + ".unity";
        public const string CrewRoomScenePath = SceneDir + "/" + SceneNames.CrewRoom + ".unity";
        public const string MissionScenePath = SceneDir + "/" + SceneNames.Mission + ".unity";

        private static readonly Dictionary<string, Material> s_materials = new Dictionary<string, Material>();

        [MenuItem("Kadenz/Build/Everything")]
        public static string BuildAll()
        {
            ProjectAssets.EnsureAll();
            EnsurePlayerLayer();
            BuildMaterials();
            var player = BuildPlayerPrefab();
            var can = BuildCanPrefab();
            var trash = BuildTrashPrefab();
            var session = BuildSessionPrefab(can, trash);
            var networkManager = BuildNetworkManagerPrefab(player, session, can, trash);
            BuildBootScene(networkManager);
            BuildCrewRoomScene();
            BuildMissionScene();
            ConfigureBuildSettings();
            RefreshInSceneNetworkIds(CrewRoomScenePath);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(BootScenePath);
            return "Built slice 0 content.";
        }

        // ---------- project settings ----------

        public static int EnsurePlayerLayer()
        {
            var player = EnsureLayer(PlayerLayerName);
            var smallProp = EnsureLayer(SmallPropLayerName);

            // Players walk through each other's colliders; soft push and bumps are handled in code.
            Physics.IgnoreLayerCollision(player, player, true);
            // Small props (cans) are below the step height: players would climb them, so they pass through
            // them and the host pushes/kicks the props in code instead.
            Physics.IgnoreLayerCollision(player, smallProp, true);
            return player;
        }

        private static int EnsureLayer(string layerName)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            var index = -1;
            for (var i = 8; i < layers.arraySize; i++)
            {
                var value = layers.GetArrayElementAtIndex(i).stringValue;
                if (value == layerName) { index = i; break; }
                if (index < 0 && string.IsNullOrEmpty(value)) index = i;
            }
            layers.GetArrayElementAtIndex(index).stringValue = layerName;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            return index;
        }

        private static void BuildMaterials()
        {
            EnsureFolder(MaterialDir);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material(lit, "M_Floor", new Color(0.55f, 0.45f, 0.34f));
            Material(lit, "M_Wall", new Color(0.42f, 0.33f, 0.26f));
            Material(lit, "M_Prop", new Color(0.62f, 0.50f, 0.32f));
            Material(lit, "M_Brass", new Color(0.72f, 0.58f, 0.28f));
            Material(lit, "M_Table", new Color(0.36f, 0.25f, 0.16f));
            Material(lit, "M_Player", Color.white);
            Material(lit, "M_Zone", Color.white);
            Material(lit, "M_UiBar", Color.white);
            Material(lit, "M_Vending", new Color(0.55f, 0.13f, 0.10f));
            Material(lit, "M_Dark", new Color(0.12f, 0.10f, 0.09f));
            Material(lit, "M_Can", new Color(0.20f, 0.65f, 0.70f));
            var trail = Material(unlit, "M_Trail", Color.white);
            trail.SetFloat("_Surface", 1f); // transparent
            trail.SetFloat("_Blend", 0f);
            trail.SetOverrideTag("RenderType", "Transparent");
            trail.renderQueue = (int)RenderQueue.Transparent;
            trail.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            trail.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            trail.SetInt("_ZWrite", 0);
            trail.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(trail);
        }

        private static Material Material(Shader shader, string name, Color color)
        {
            var path = $"{MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            s_materials[name] = material;
            return material;
        }

        private static Material Mat(string name) => s_materials[name];

        // ---------- prefabs ----------

        private static GameObject BuildPlayerPrefab()
        {
            EnsureFolder(PrefabDir);
            var tuning = ProjectAssets.EnsureTuning();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ProjectAssets.InputActionsPath);
            var layer = LayerMask.NameToLayer(PlayerLayerName);

            var root = new GameObject("PF_CrewPlayer") { layer = layer };
            var controller = root.AddComponent<CharacterController>();
            controller.radius = tuning.PlayerRadius;
            controller.height = tuning.PlayerHeight;
            controller.center = new Vector3(0f, tuning.PlayerHeight * 0.5f, 0f);
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.02f;
            controller.minMoveDistance = 0f;

            root.AddComponent<NetworkObject>();
            var networkTransform = root.AddComponent<NetworkTransform>();
            networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            networkTransform.SyncRotAngleX = false;
            networkTransform.SyncRotAngleZ = false;
            networkTransform.SyncScaleX = false;
            networkTransform.SyncScaleY = false;
            networkTransform.SyncScaleZ = false;
            networkTransform.Interpolate = true;

            var motor = root.AddComponent<PlayerMotor>();
            var input = root.AddComponent<PlayerInputReader>();
            var visuals = root.AddComponent<PlayerVisuals>();
            var crew = root.AddComponent<CrewPlayer>();

            // Visual children only: art replaces these through a prefab variant.
            var visual = Child("Visual", root.transform, Vector3.zero);
            var wobble = Child("Wobble", visual.transform, Vector3.zero);
            var body = Primitive(PrimitiveType.Capsule, "SM_CrewBody", wobble.transform,
                new Vector3(0f, tuning.PlayerHeight * 0.5f, 0f),
                new Vector3(tuning.PlayerRadius * 2f, tuning.PlayerHeight * 0.5f, tuning.PlayerRadius * 2f),
                Mat("M_Player"), collider: false);
            // A nose so facing is readable.
            Primitive(PrimitiveType.Cube, "SM_Nose", wobble.transform,
                new Vector3(0f, tuning.PlayerHeight * 0.72f, tuning.PlayerRadius * 0.9f),
                new Vector3(0.18f, 0.12f, 0.2f), Mat("M_Brass"), collider: false);

            // Where a carried can sits: in front of the chest, leaning with the body.
            var holdPoint = Child("HoldPoint", wobble.transform, new Vector3(0f, tuning.PlayerHeight * 0.42f, tuning.PlayerRadius + 0.12f));

            var nameTag = Label("NameTag", visual.transform, new Vector3(0f, tuning.PlayerHeight + 0.45f, 0f), 0.09f);

            var trailObject = Child("DashTrail", visual.transform, new Vector3(0f, tuning.PlayerHeight * 0.4f, 0f));
            var trail = trailObject.AddComponent<TrailRenderer>();
            trail.time = 0.3f;
            trail.widthMultiplier = tuning.PlayerRadius * 1.6f;
            trail.minVertexDistance = 0.05f;
            trail.sharedMaterial = Mat("M_Trail");
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;

            // Shown to the local player while a dash is available. Floats above the name tag so it does not look like part of the figure.
            var dashReady = Primitive(PrimitiveType.Sphere, "DashReadyDot", visual.transform,
                new Vector3(0f, tuning.PlayerHeight + 1.35f, 0f), Vector3.one * 0.14f, Mat("M_UiBar"), collider: false);
            dashReady.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var catchText = Label("CatchFlyout", visual.transform, new Vector3(0f, tuning.PlayerHeight + 1.6f, 0f), 0.09f);
            catchText.text = "Catch!";
            catchText.color = new Color(1f, 0.85f, 0.3f);
            var catchFlyout = catchText.gameObject.AddComponent<Flyout>();
            Assign(catchFlyout, "_text", catchText);

            // Local aiming aid (dots along the predicted flight, landing marker) and the catch disc.
            // Outside Visual so it neither leans nor shrinks with the body; positions are set in world space.
            var aimRoot = Child("AimIndicator", root.transform, Vector3.zero);
            var aim = aimRoot.AddComponent<ThrowAimIndicator>();
            var dots = new Object[10];
            for (var i = 0; i < dots.Length; i++)
            {
                var dot = Primitive(PrimitiveType.Sphere, $"AimDot{i}", aimRoot.transform, Vector3.zero, Vector3.one * 0.07f, Mat("M_UiBar"), collider: false);
                dot.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                dots[i] = dot.transform;
            }
            var aimTarget = Primitive(PrimitiveType.Cylinder, "AimTarget", aimRoot.transform, Vector3.zero,
                new Vector3(0.4f, 0.01f, 0.4f), Mat("M_UiBar"), collider: false);
            aimTarget.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var catchDisc = Primitive(PrimitiveType.Cylinder, "CatchDisc", aimRoot.transform, new Vector3(0f, 0.015f, 0f),
                new Vector3(tuning.CatchRadius * 2f, 0.01f, tuning.CatchRadius * 2f), Mat("M_Brass"), collider: false);
            catchDisc.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            AssignArray(aim, "_dots", dots);
            Assign(aim, "_target", aimTarget.transform);
            Assign(aim, "_catchDisc", catchDisc.transform);
            var blockers = Physics.DefaultRaycastLayers & ~(1 << layer) & ~(1 << LayerMask.NameToLayer(SmallPropLayerName));
            AssignMask(aim, "_blockers", blockers);

            Assign(motor, "_tuning", tuning);
            Assign(motor, "_controller", controller);
            Assign(input, "_actions", actions);
            Assign(visuals, "_visualRoot", visual);
            Assign(visuals, "_wobbleRoot", wobble.transform);
            Assign(visuals, "_body", body.GetComponent<Renderer>());
            Assign(visuals, "_nameTag", nameTag);
            Assign(visuals, "_trail", trail);
            Assign(visuals, "_dashReadyDot", dashReady);
            Assign(visuals, "_catchFlyout", catchFlyout);
            Assign(visuals, "_holdPoint", holdPoint.transform);
            Assign(crew, "_motor", motor);
            Assign(crew, "_input", input);
            Assign(crew, "_visuals", visuals);
            Assign(crew, "_networkTransform", networkTransform);
            Assign(crew, "_controller", controller);
            Assign(crew, "_aim", aim);

            return SavePrefab(root, PlayerPrefabPath);
        }

        /// <summary>
        /// Root of a small runtime prop (can, trash): host-simulated rigidbody on the SmallProp layer, synced
        /// to clients, joins the room's prop list while it exists. The collider is a flat-sided cylinder.
        /// </summary>
        private static (GameObject root, DashableProp prop, Collider collider, GameObject visual) SmallPropRoot(
            string name, float radius, float height, float mass)
        {
            var layer = LayerMask.NameToLayer(SmallPropLayerName);
            var root = new GameObject(name) { layer = layer };
            var body = root.AddComponent<Rigidbody>();
            body.mass = mass;
            body.linearDamping = 0.3f;
            body.angularDamping = 0.3f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<NetworkObject>();
            var networkTransform = root.AddComponent<NetworkTransform>();
            networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            networkTransform.SyncScaleX = false;
            networkTransform.SyncScaleY = false;
            networkTransform.SyncScaleZ = false;
            networkTransform.Interpolate = true;
            root.AddComponent<NetworkRigidbody>();
            var prop = root.AddComponent<DashableProp>();

            var colliderObject = Child("Collider", root.transform, new Vector3(0f, height * 0.5f, 0f));
            colliderObject.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            var meshCollider = colliderObject.AddComponent<MeshCollider>();
            var template = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            meshCollider.sharedMesh = template.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(template);
            meshCollider.convex = true;

            var visual = Child("Visual", root.transform, Vector3.zero);

            Assign(prop, "_body", body);
            AssignFloat(prop, "_radius", radius);
            Assign(prop, "_whenLost", (int)LostBehaviour.Disappear);
            AssignBool(prop, "_registerAtRuntime", true);
            return (root, prop, meshCollider, visual);
        }

        /// <summary>A drink can from the vending machine: can be kicked, picked up, dropped and drunk.</summary>
        private static GameObject BuildCanPrefab()
        {
            const float radius = 0.09f;
            const float height = 0.28f;
            var (root, prop, collider, visual) = SmallPropRoot("PF_Can", radius, height, 0.3f);
            var can = root.AddComponent<Can>();
            var crewCan = root.AddComponent<CrewCan>();

            Primitive(PrimitiveType.Cylinder, "SM_Can", visual.transform, new Vector3(0f, height * 0.5f, 0f),
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), Mat("M_Can"), collider: false);
            Primitive(PrimitiveType.Cylinder, "SM_CanLid", visual.transform, new Vector3(0f, height + 0.005f, 0f),
                new Vector3(radius * 1.7f, 0.006f, radius * 1.7f), Mat("M_Brass"), collider: false);

            // Star shown while the local player could catch the can; outside Visual, so it does not tumble.
            var sparkle = Child("CatchSparkle", root.transform, Vector3.zero);
            sparkle.AddComponent<MeshFilter>();
            var sparkleRenderer = sparkle.AddComponent<MeshRenderer>();
            sparkleRenderer.sharedMaterial = Mat("M_Trail");
            sparkleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            sparkleRenderer.receiveShadows = false;

            Assign(can, "_sparkle", sparkle.AddComponent<CatchSparkle>());
            Assign(can, "_prop", prop);
            Assign(can, "_visual", visual.transform);
            Assign(can, "_collider", collider);
            Assign(crewCan, "_can", can);
            Assign(crewCan, "_prop", prop);
            return SavePrefab(root, CanPrefabPath);
        }

        /// <summary>A crushed can left after drinking; shrinks away after a few seconds.</summary>
        private static GameObject BuildTrashPrefab()
        {
            const float radius = 0.1f;
            const float height = 0.06f;
            var (root, _, _, visual) = SmallPropRoot("PF_Trash", radius, height, 0.15f);
            var trash = root.AddComponent<Trash>();
            var crushed = Primitive(PrimitiveType.Cylinder, "SM_Trash", visual.transform, new Vector3(0f, height * 0.5f, 0f),
                new Vector3(radius * 2f, height * 0.5f, radius * 1.6f), Mat("M_Can"), collider: false);
            crushed.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            Assign(trash, "_tuning", ProjectAssets.EnsureTuning());
            Assign(trash, "_visual", visual.transform);
            return SavePrefab(root, TrashPrefabPath);
        }

        private static GameObject BuildSessionPrefab(GameObject can, GameObject trash)
        {
            var root = new GameObject("PF_CrewSession");
            root.AddComponent<NetworkObject>();
            var session = root.AddComponent<CrewSession>();
            Assign(session, "_tuning", ProjectAssets.EnsureTuning());
            Assign(session, "_canPrefab", can.GetComponent<NetworkObject>());
            Assign(session, "_trashPrefab", trash.GetComponent<NetworkObject>());
            return SavePrefab(root, SessionPrefabPath);
        }

        private static GameObject BuildNetworkManagerPrefab(GameObject player, GameObject session, GameObject can, GameObject trash)
        {
            var root = new GameObject("PF_NetworkManager");
            var networkManager = root.AddComponent<NetworkManager>();
            var transport = root.AddComponent<UnityTransport>();
            var connection = root.AddComponent<ConnectionController>();
            var ui = root.AddComponent<ConnectionUI>();
            var hud = root.AddComponent<CrewHud>();

            networkManager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = player,
                EnableSceneManagement = true,
                ConnectionApproval = true,
                TickRate = 60,
            };
            var prefabs = EnsurePrefabList(player, session, can, trash);
            networkManager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabs);

            Assign(connection, "_networkManager", networkManager);
            Assign(connection, "_transport", transport);
            Assign(connection, "_sessionPrefab", session.GetComponent<NetworkObject>());
            Assign(connection, "_tuning", ProjectAssets.EnsureTuning());
            Assign(ui, "_connection", connection);
            Assign(hud, "_networkManager", networkManager);

            return SavePrefab(root, NetworkManagerPrefabPath);
        }

        private static NetworkPrefabsList EnsurePrefabList(params GameObject[] prefabs)
        {
            const string path = Root + "/Settings/NetworkPrefabs.asset";
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(path);
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(list, path);
            }
            foreach (var prefab in prefabs)
            {
                if (list.PrefabList.All(p => p.Prefab != prefab)) list.Add(new NetworkPrefab { Prefab = prefab });
            }
            EditorUtility.SetDirty(list);
            return list;
        }

        // ---------- scenes ----------

        private static void BuildBootScene(GameObject networkManagerPrefab)
        {
            var scene = NewScene();
            var cam = Camera(new Vector3(0f, 1f, -10f), Quaternion.identity);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.12f, 0.09f);
            var boot = new GameObject("Bootstrap");
            Assign(boot.AddComponent<Bootstrapper>(), "_networkManagerPrefab", networkManagerPrefab.GetComponent<NetworkManager>());
            Save(scene, BootScenePath);
        }

        private static void BuildCrewRoomScene()
        {
            var tuning = ProjectAssets.EnsureTuning();
            var scene = NewScene();
            Camera(new Vector3(0f, 12.5f, -8.9f), Quaternion.Euler(55f, 0f, 0f));
            Sun();

            // --- greybox (pure visuals + static colliders) ---
            var greybox = new GameObject("Greybox").transform;
            Primitive(PrimitiveType.Cube, "SM_Floor", greybox, new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 8f), Mat("M_Floor"));
            // The north wall has an opening onto the balcony (x 2..5).
            Primitive(PrimitiveType.Cube, "SM_Wall_North_W", greybox, new Vector3(-2.1f, 0.3f, 4.1f), new Vector3(8.2f, 0.6f, 0.2f), Mat("M_Wall"));
            Primitive(PrimitiveType.Cube, "SM_Wall_North_E", greybox, new Vector3(5.6f, 0.3f, 4.1f), new Vector3(1.2f, 0.6f, 0.2f), Mat("M_Wall"));
            Primitive(PrimitiveType.Cube, "SM_Wall_South", greybox, new Vector3(0f, 0.3f, -4.1f), new Vector3(12.4f, 0.6f, 0.2f), Mat("M_Wall"));
            Primitive(PrimitiveType.Cube, "SM_Wall_West", greybox, new Vector3(-6.1f, 0.3f, 0f), new Vector3(0.2f, 0.6f, 8f), Mat("M_Wall"));
            Primitive(PrimitiveType.Cube, "SM_Wall_East", greybox, new Vector3(6.1f, 0.3f, 0f), new Vector3(0.2f, 0.6f, 8f), Mat("M_Wall"));
            Primitive(PrimitiveType.Cube, "SM_EngineeringHatch", greybox, new Vector3(-5.5f, 0.6f, 0f), new Vector3(0.8f, 1.2f, 2.2f), Mat("M_Brass"));
            Primitive(PrimitiveType.Cylinder, "SM_CockpitLift", greybox, new Vector3(5.3f, 1f, 0f), new Vector3(1.3f, 1f, 1.3f), Mat("M_Brass"));
            Primitive(PrimitiveType.Cube, "SM_Crate_01", greybox, new Vector3(-1.9f, 0.35f, -2.7f), Vector3.one * 0.7f, Mat("M_Prop"));
            Primitive(PrimitiveType.Cube, "SM_Crate_02", greybox, new Vector3(2.5f, 0.35f, 2.9f), Vector3.one * 0.7f, Mat("M_Prop"));
            Primitive(PrimitiveType.Cube, "SM_Crate_03", greybox, new Vector3(-4.6f, 0.35f, 3.0f), Vector3.one * 0.7f, Mat("M_Prop"));
            BuildBounds(greybox);
            BuildBalcony(greybox);

            var propRoot = new GameObject("Props").transform;
            var props = new Object[]
            {
                BuildStool(propRoot, "Prop_Stool_01", new Vector3(1.9f, 0f, -2.5f)),
                BuildStool(propRoot, "Prop_Stool_02", new Vector3(-2.9f, 0f, 2.7f)),
                BuildStool(propRoot, "Prop_Stool_03", new Vector3(4.4f, 0f, -2.9f)),
            };

            // --- logic ---
            var logic = new GameObject("CrewRoom");
            var room = logic.AddComponent<CrewRoom>();

            var mapTable = new GameObject("MapTable");
            mapTable.transform.SetParent(logic.transform);
            mapTable.transform.position = new Vector3(0f, 0f, 2.6f);
            Primitive(PrimitiveType.Cube, "SM_MapTable", mapTable.transform, new Vector3(0f, 0.45f, 2.6f), new Vector3(3f, 0.9f, 1.6f), Mat("M_Table"));
            var mapAnchor = Child("Anchor_Interact_MapTable", mapTable.transform, new Vector3(0f, 0f, 1.45f));
            var interactable = mapTable.AddComponent<Interactable>();
            Assign(interactable, "_interactionId", "map_table");
            Assign(interactable, "_anchor", mapAnchor.transform);

            var respawn = BuildElevator(logic.transform, new Vector3(-5f, 0f, -3.05f));
            var vending = BuildVendingMachine(logic.transform, new Vector3(5.6f, 0f, 2.4f));

            var engineer = BuildZone(logic.transform, Role.Engineer, new Vector3(-3.9f, 0f, 0f), tuning);
            var pilot = BuildZone(logic.transform, Role.Pilot, new Vector3(3.6f, 0f, 0f), tuning);

            var spawnRoot = new GameObject("SpawnPoints").transform;
            spawnRoot.SetParent(logic.transform);
            var spawnPositions = new[]
            {
                new Vector3(-1.2f, 0f, -0.6f), new Vector3(1.2f, 0f, -0.6f),
                new Vector3(-1.2f, 0f, -1.9f), new Vector3(1.2f, 0f, -1.9f),
            };
            var spawns = new Transform[spawnPositions.Length];
            for (var i = 0; i < spawns.Length; i++)
            {
                var spawn = Child($"Spawn_{i + 1:00}", spawnRoot, spawnPositions[i]);
                spawn.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                spawns[i] = spawn.transform;
            }

            AssignArray(room, "_zones", new Object[] { engineer, pilot });
            AssignArray(room, "_spawnPoints", spawns.Cast<Object>().ToArray());
            AssignArray(room, "_interactables", new Object[] { interactable, vending });
            AssignArray(room, "_props", props);
            Assign(room, "_targetPrompt", BuildPrompt(logic.transform, "Prompt_Target"));
            Assign(room, "_respawnPoint", respawn);
            Save(scene, CrewRoomScenePath);
        }

        /// <summary>
        /// Invisible walls and a lid around the room. The visible walls are low so the camera sees over them;
        /// these stop players and flying props from getting out.
        /// </summary>
        private static void BuildBounds(Transform parent)
        {
            const float height = 3f;
            var bounds = new GameObject("Bounds").transform;
            bounds.SetParent(parent, false);
            BoundsBox(bounds, "Bound_North_W", new Vector3(-2.1f, height * 0.5f, 4.1f), new Vector3(8.2f, height, 0.2f));
            BoundsBox(bounds, "Bound_North_E", new Vector3(5.6f, height * 0.5f, 4.1f), new Vector3(1.2f, height, 0.2f));
            BoundsBox(bounds, "Bound_South", new Vector3(0f, height * 0.5f, -4.1f), new Vector3(12.4f, height, 0.2f));
            BoundsBox(bounds, "Bound_West", new Vector3(-6.1f, height * 0.5f, 0f), new Vector3(0.2f, height, 8.4f));
            BoundsBox(bounds, "Bound_East", new Vector3(6.1f, height * 0.5f, 0f), new Vector3(0.2f, height, 8.4f));
            BoundsBox(bounds, "Bound_Lid", new Vector3(0f, height + 0.1f, 0f), new Vector3(12.4f, 0.2f, 8.4f));
        }

        /// <summary>
        /// A balcony outside the north wall without a railing: players (and stools) can fall off it
        /// and come back at the elevator.
        /// </summary>
        private static void BuildBalcony(Transform parent)
        {
            var balcony = new GameObject("Balcony").transform;
            balcony.SetParent(parent, false);
            Primitive(PrimitiveType.Cube, "SM_BalconyFloor", balcony, new Vector3(3.5f, -0.1f, 5.1f), new Vector3(3f, 0.2f, 2f), Mat("M_Floor"));
            // A brass trim along the open edges hints that this is the end of the deck (no collider: you can walk off).
            Primitive(PrimitiveType.Cube, "SM_BalconyTrim_N", balcony, new Vector3(3.5f, 0.01f, 6.05f), new Vector3(3f, 0.02f, 0.1f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_BalconyTrim_W", balcony, new Vector3(2.05f, 0.01f, 5.1f), new Vector3(0.1f, 0.02f, 2f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_BalconyTrim_E", balcony, new Vector3(4.95f, 0.01f, 5.1f), new Vector3(0.1f, 0.02f, 2f), Mat("M_Brass"), collider: false);
            // Struts under the deck so it reads as hanging off the hull.
            Primitive(PrimitiveType.Cube, "SM_BalconyStrut_W", balcony, new Vector3(2.3f, -0.7f, 4.8f), new Vector3(0.15f, 1.2f, 0.15f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_BalconyStrut_E", balcony, new Vector3(4.7f, -0.7f, 4.8f), new Vector3(0.15f, 1.2f, 0.15f), Mat("M_Brass"), collider: false);
        }

        /// <summary>A floating button hint, shown only for the local player by its own instance.</summary>
        private static InteractionPrompt BuildPrompt(Transform parent, string name)
        {
            var text = Label(name, parent, Vector3.zero, 0.065f);
            text.text = "";
            text.color = new Color(1f, 0.95f, 0.7f);
            var prompt = text.gameObject.AddComponent<InteractionPrompt>();
            Assign(prompt, "_text", text);
            return prompt;
        }

        /// <summary>Vending machine against the east wall, facing into the room (-x). Hands out cans.</summary>
        private static VendingMachine BuildVendingMachine(Transform parent, Vector3 floorCenter)
        {
            const float depth = 0.6f;
            const float height = 1.7f;
            const float width = 0.9f;
            var root = Child("VendingMachine", parent, floorCenter);
            var blocker = root.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0f, height * 0.5f, 0f);
            blocker.size = new Vector3(depth, height, width);

            var front = floorCenter.x - depth * 0.5f;
            var visual = Child("Visual", root.transform, floorCenter);
            Primitive(PrimitiveType.Cube, "SM_VendingBody", visual.transform, floorCenter + new Vector3(0f, height * 0.5f, 0f),
                new Vector3(depth, height, width), Mat("M_Vending"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_VendingWindow", visual.transform, new Vector3(front - 0.01f, 1.1f, floorCenter.z - 0.08f),
                new Vector3(0.02f, 0.8f, 0.6f), Mat("M_Dark"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_VendingButton", visual.transform, new Vector3(front - 0.02f, 1.1f, floorCenter.z + 0.32f),
                new Vector3(0.03f, 0.12f, 0.1f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_VendingSlot", visual.transform, new Vector3(front - 0.01f, 0.3f, floorCenter.z),
                new Vector3(0.02f, 0.2f, 0.5f), Mat("M_Dark"), collider: false);
            Label("Label", visual.transform, floorCenter + new Vector3(0f, height + 0.15f, 0f), 0.06f).text = "Vending";

            var anchor = Child("Anchor_Interact_VendingMachine", root.transform, new Vector3(front - 0.55f, 0f, floorCenter.z));
            var dispense = Child("DispensePoint", root.transform, new Vector3(front - 0.12f, 0.2f, floorCenter.z));
            dispense.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            var machine = root.AddComponent<VendingMachine>();
            Assign(machine, "_interactionId", "vending_machine");
            Assign(machine, "_anchor", anchor.transform);
            Assign(machine, "_dispensePoint", dispense.transform);
            Assign(machine, "_promptText", "Get a can");
            var promptPoint = Child("PromptPoint", root.transform, new Vector3(front - 0.35f, 0.95f, floorCenter.z));
            Assign(machine, "_promptPoint", promptPoint.transform);
            Assign(machine, "_visual", visual.transform);
            return machine;
        }

        /// <summary>The elevator players come back in after falling out. Returns the respawn anchor.</summary>
        private static Transform BuildElevator(Transform parent, Vector3 center)
        {
            var elevator = Child("Elevator", parent, center);
            var visual = Child("Visual", elevator.transform, center);
            Primitive(PrimitiveType.Cube, "SM_ElevatorPlate", visual.transform, center + new Vector3(0f, 0.015f, 0f), new Vector3(1.3f, 0.03f, 1.3f), Mat("M_Brass"), collider: false);
            Primitive(PrimitiveType.Cube, "SM_ElevatorPost_NW", visual.transform, center + new Vector3(-0.6f, 1f, 0.6f), new Vector3(0.1f, 2f, 0.1f), Mat("M_Brass"));
            Primitive(PrimitiveType.Cube, "SM_ElevatorPost_SW", visual.transform, center + new Vector3(-0.6f, 1f, -0.6f), new Vector3(0.1f, 2f, 0.1f), Mat("M_Brass"));
            Primitive(PrimitiveType.Cube, "SM_ElevatorBeam", visual.transform, center + new Vector3(-0.6f, 2.05f, 0f), new Vector3(0.12f, 0.1f, 1.3f), Mat("M_Brass"), collider: false);
            Label("Label", visual.transform, center + new Vector3(0f, 2.1f, 0f), 0.07f).text = "Elevator";
            var anchor = Child("Anchor_Respawn_Elevator", elevator.transform, center);
            // Face into the room.
            anchor.transform.rotation = Quaternion.Euler(0f, 60f, 0f);
            return anchor.transform;
        }

        private static void BoundsBox(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = Child(name, parent, center);
            go.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>A stool players can kick around: host-simulated rigidbody, synced to clients.</summary>
        private static DashableProp BuildStool(Transform parent, string name, Vector3 floorPosition)
        {
            const float radius = 0.25f;
            const float height = 0.45f;
            var root = Child(name, parent, floorPosition);
            var body = root.AddComponent<Rigidbody>();
            body.mass = 2f;
            body.linearDamping = 0.4f;
            body.angularDamping = 0.6f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<NetworkObject>();
            var networkTransform = root.AddComponent<NetworkTransform>();
            networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            networkTransform.SyncScaleX = false;
            networkTransform.SyncScaleY = false;
            networkTransform.SyncScaleZ = false;
            networkTransform.Interpolate = true;
            root.AddComponent<NetworkRigidbody>();
            var prop = root.AddComponent<DashableProp>();

            // Flat-sided collider: the default cylinder collider is a capsule, which players could slide up onto.
            var colliderObject = Child("Collider", root.transform, floorPosition + new Vector3(0f, height * 0.5f, 0f));
            colliderObject.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            var meshCollider = colliderObject.AddComponent<MeshCollider>();
            var template = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            meshCollider.sharedMesh = template.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(template);
            meshCollider.convex = true;

            var visual = Child("Visual", root.transform, floorPosition);
            Primitive(PrimitiveType.Cylinder, "SM_Stool", visual.transform, floorPosition + new Vector3(0f, height * 0.5f, 0f),
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), Mat("M_Prop"), collider: false);

            Assign(prop, "_body", body);
            AssignFloat(prop, "_radius", radius);
            Assign(prop, "_whenLost", (int)LostBehaviour.RespawnAtOrigin);
            return prop;
        }

        private static RoleZone BuildZone(Transform parent, Role role, Vector3 center, HubTuning tuning)
        {
            var label = role == Role.Pilot ? "Pilot" : "Engineer";
            var zoneObject = Child($"Zone_{label}", parent, center);
            var zone = zoneObject.AddComponent<RoleZone>();
            var anchor = Child($"Anchor_Zone_{label}", zoneObject.transform, center);

            var size = tuning.ZoneSize;
            var visual = Child("Visual", zoneObject.transform, center);
            var floor = Primitive(PrimitiveType.Cube, "SM_ZoneFloor", visual.transform, center + new Vector3(0f, 0.01f, 0f),
                new Vector3(size, 0.02f, size), Mat("M_Zone"), collider: false);
            const float edge = 0.1f;
            var half = size * 0.5f;
            var frame = new[]
            {
                Primitive(PrimitiveType.Cube, "SM_ZoneEdge_N", visual.transform, center + new Vector3(0f, 0.03f, half), new Vector3(size + edge, 0.04f, edge), Mat("M_Zone"), collider: false),
                Primitive(PrimitiveType.Cube, "SM_ZoneEdge_S", visual.transform, center + new Vector3(0f, 0.03f, -half), new Vector3(size + edge, 0.04f, edge), Mat("M_Zone"), collider: false),
                Primitive(PrimitiveType.Cube, "SM_ZoneEdge_W", visual.transform, center + new Vector3(-half, 0.03f, 0f), new Vector3(edge, 0.04f, size + edge), Mat("M_Zone"), collider: false),
                Primitive(PrimitiveType.Cube, "SM_ZoneEdge_E", visual.transform, center + new Vector3(half, 0.03f, 0f), new Vector3(edge, 0.04f, size + edge), Mat("M_Zone"), collider: false),
            }.Select(go => (Object)go.GetComponent<Renderer>()).ToArray();
            var text = Label("Label", visual.transform, center + new Vector3(0f, 1.9f, half), 0.11f);

            Assign(zone, "_role", (int)role);
            Assign(zone, "_tuning", tuning);
            Assign(zone, "_floor", floor.GetComponent<Renderer>());
            AssignArray(zone, "_frame", frame);
            Assign(zone, "_label", text);
            Assign(zone, "_anchor", anchor.transform);
            return zone;
        }

        private static void BuildMissionScene()
        {
            var scene = NewScene();
            var cam = Camera(new Vector3(0f, 8f, -8f), Quaternion.Euler(45f, 0f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.5f, 0.65f);
            Sun();
            var root = new GameObject("MissionStub");
            Primitive(PrimitiveType.Cube, "SM_Ground", root.transform, new Vector3(0f, -0.1f, 0f), new Vector3(14f, 0.2f, 8f), Mat("M_Floor"));
            var cockpit = Primitive(PrimitiveType.Cube, "SM_CockpitMarker", root.transform, new Vector3(3.5f, 1f, 0f), new Vector3(1.6f, 2f, 1.6f), Mat("M_Zone"));
            var engineering = Primitive(PrimitiveType.Cube, "SM_EngineeringMarker", root.transform, new Vector3(-3.5f, 1f, 0f), new Vector3(1.6f, 2f, 1.6f), Mat("M_Zone"));
            var cockpitLabel = Label("CockpitLabel", root.transform, new Vector3(3.5f, 2.2f, 0f), 0.07f);
            var engineeringLabel = Label("EngineeringLabel", root.transform, new Vector3(-3.5f, 2.2f, 0f), 0.07f);
            var view = root.AddComponent<MissionStubView>();
            Assign(view, "_cockpitMarker", cockpit.GetComponent<Renderer>());
            Assign(view, "_engineeringMarker", engineering.GetComponent<Renderer>());
            Assign(view, "_cockpitLabel", cockpitLabel);
            Assign(view, "_engineeringLabel", engineeringLabel);
            Save(scene, MissionScenePath);
        }

        /// <summary>
        /// NGO derives an in-scene NetworkObject's id from its place in the saved scene, so objects created
        /// in a new, unsaved scene still have id 0. Reopen the saved scene, let NGO generate the ids, save again.
        /// </summary>
        private static void RefreshInSceneNetworkIds(string scenePath)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var validate = typeof(NetworkObject).GetMethod("OnValidate",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var networkObject in root.GetComponentsInChildren<NetworkObject>(true))
                {
                    validate?.Invoke(networkObject, null);
                    EditorUtility.SetDirty(networkObject);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(CrewRoomScenePath, true),
                new EditorBuildSettingsScene(MissionScenePath, true),
            };
        }

        // ---------- helpers ----------

        private static Scene NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        private static void Save(Scene scene, string path)
        {
            EnsureFolder(SceneDir);
            EditorSceneManager.SaveScene(scene, path);
        }

        private static Camera Camera(Vector3 position, Quaternion rotation)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.SetPositionAndRotation(position, rotation);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 45f;
            go.AddComponent<AudioListener>();
            return cam;
        }

        private static void Sun()
        {
            var go = new GameObject("Sun");
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.92f, 0.78f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
        }

        private static GameObject Child(string name, Transform parent, Vector3 worldPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPosition;
            go.layer = parent.gameObject.layer;
            return go;
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 worldPosition, Vector3 scale, Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPosition;
            go.transform.localScale = scale;
            go.layer = parent.gameObject.layer;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static TextMesh Label(string name, Transform parent, Vector3 worldPosition, float characterSize)
        {
            var go = Child(name, parent, worldPosition);
            go.AddComponent<Billboard>();
            var text = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.fontSize = 48;
            text.characterSize = characterSize;
            text.anchor = TextAnchor.LowerCenter;
            text.alignment = TextAlignment.Center;
            text.fontStyle = FontStyle.Bold;
            text.text = name;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            return text;
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Assign(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field) ?? throw new System.ArgumentException($"{target.GetType().Name} has no field {field}");
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignMask(Object target, string field, int mask)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = mask;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(Object target, string field, int enumValue)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).enumValueIndex = enumValue;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
