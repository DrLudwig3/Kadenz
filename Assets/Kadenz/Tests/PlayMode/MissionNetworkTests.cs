using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kadenz.Content;
using Kadenz.Core;
using Kadenz.Core.Pilot;
using Kadenz.Core.Sequences;
using Kadenz.Hub;
using Kadenz.Net;
using Kadenz.Pilot;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.TestHelpers.Runtime;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Kadenz.Tests.PlayMode
{
    /// <summary>
    /// A mission with host + 2 clients: engineers build on the real deck, the pilot's combat runs on one
    /// machine only, and what the others need arrives there.
    /// </summary>
#if UNITY_EDITOR
    public class MissionNetworkTests : NetcodeIntegrationTest
    {
        private const string PrefabDir = "Assets/Kadenz/Prefabs/";

        private readonly List<GameObject> _prefabs = new List<GameObject>();
        private HubTuning _tuning;
        private CrewSession _session;

        protected override int NumberOfClients => 2;

        protected override void OnOneTimeSetup()
        {
            foreach (var name in new[] { "PF_CrewPlayer", "PF_CrewSession", "PF_Can", "PF_Trash", "PF_Token", "PF_Battery" })
                _prefabs.Add(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}{name}.prefab"));
            _tuning = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HubTuning>("Assets/Kadenz/Settings/HubTuning.asset"));
            _tuning.CountdownSeconds = 0f;
        }

        protected override void OnOneTimeTearDown() => Object.DestroyImmediate(_tuning);

        protected override void OnServerAndClientsCreated()
        {
            foreach (var networkManager in m_NetworkManagers)
            {
                networkManager.AddNetworkPrefab(m_PlayerPrefab);
                networkManager.NetworkConfig.PlayerPrefab = _prefabs[0];
                foreach (var prefab in _prefabs) networkManager.AddNetworkPrefab(prefab);
            }
        }

        protected override IEnumerator OnServerAndClientsConnected()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Mission, LoadSceneMode.Additive);
            var instance = Object.Instantiate(_prefabs[1]).GetComponent<NetworkObject>();
            _session = instance.GetComponent<CrewSession>();
            _session.SetTuningForTests(_tuning);
            _session.SkipSceneLoads = true;
            SpawnObjectInstance(instance, m_ServerNetworkManager);
            yield return WaitForConditionOrTimeOut(() => m_ClientNetworkManagers.All(nm => CrewSession.For(nm) != null));
            AssertOnTimeout("clients did not receive the session");
        }

        protected override IEnumerator OnTearDown()
        {
            var scene = SceneManager.GetSceneByName(SceneNames.Mission);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        // ---------- helpers ----------

        private static MissionLink LinkOf(NetworkManager networkManager) => CrewSession.For(networkManager).Mission;

        private CrewPlayer HostCopyOf(NetworkManager networkManager) => CrewPlayer.FindFor(m_ServerNetworkManager, networkManager.LocalClientId);

        private IEnumerator StartMission(NetworkManager pilot, NetworkManager engineer)
        {
            _session.Slots.Enter(engineer.LocalClientId, Role.Engineer);
            _session.Slots.Enter(pilot.LocalClientId, Role.Pilot);
            yield return WaitForConditionOrTimeOut(() => _session.State == FlowState.Launching);
            AssertOnTimeout("mission did not launch");
            _session.OnMissionSceneLoaded();
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm =>
                CrewSession.For(nm).InMission && LinkOf(nm).Info.Running && LinkOf(nm).HasLoadout));
            AssertOnTimeout("mission did not start everywhere");
        }

        private IEnumerator Use(CrewPlayer player, string interactionId)
        {
            Assert.That(CrewRoom.Active.TryGetInteractable(interactionId, out var target), Is.True, interactionId);
            player.SendTeleport(target.AnchorPosition, 0f);
            yield return WaitForConditionOrTimeOut(() => (player.transform.position - target.AnchorPosition).magnitude < 0.3f);
            AssertOnTimeout($"player did not reach {interactionId}");
            _session.HandleInteract(player, interactionId);
        }

        private IEnumerator WaitForTokens(int slot, string tokens)
        {
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm => LinkOf(nm).TokensOf(slot) == tokens));
            AssertOnTimeout($"slot {slot} is not {tokens} everywhere: {string.Join(", ", m_NetworkManagers.Select(nm => LinkOf(nm).TokensOf(slot)))}");
        }

        private static int TokensSeenBy(NetworkManager networkManager, char symbol) =>
            networkManager.SpawnManager.SpawnedObjectsList.Count(o => o.TryGetComponent(out CrewToken token) && token.Symbol == symbol);

        // ---------- tests ----------

        [UnityTest]
        public IEnumerator EngineerBuilds_PilotFiresIt_EveryoneSeesIt([Values(true, false)] bool pilotIsHost)
        {
            var pilot = pilotIsHost ? m_ServerNetworkManager : m_ClientNetworkManagers[0];
            var engineer = m_ClientNetworkManagers[1];
            yield return StartMission(pilot, engineer);
            var builder = HostCopyOf(engineer);

            // LAL → LALA → LALAL: carried over from the crates by hand.
            yield return Use(builder, "crate_A");
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm =>
                CrewPlayer.FindFor(nm, engineer.LocalClientId).CarriedToken == 'A'));
            AssertOnTimeout("the carried token is not seen everywhere");
            yield return Use(builder, "socket_0_3");
            Assert.That(builder.IsCarrying, Is.False);
            yield return Use(builder, "crate_L");
            yield return Use(builder, "socket_0_4");
            yield return WaitForTokens(0, "LALAL.");

            var seen = new Dictionary<NetworkManager, string>();
            foreach (var nm in m_NetworkManagers) LinkOf(nm).Fired += (slot, tokens, fizzled) => seen[nm] = $"{slot} {tokens} {fizzled}";

            var runner = new PilotRunner(LinkOf(pilot));
            runner.Tick(0.02f, new PilotInput { Primary = true });
            Assert.That(runner.Sim.Shots.Count, Is.EqualTo(2), "the pilot fires at once, without waiting for the host");

            yield return WaitForConditionOrTimeOut(() => seen.Count == 3);
            AssertOnTimeout("not everyone saw the slot fire");
            Assert.That(seen.Values, Is.All.EqualTo("0 LALAL. 0"));

            for (var i = 0; i < 20; i++) runner.Tick(0.05f, default);
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm => LinkOf(nm).Status.Scroll > 3f));
            AssertOnTimeout("the distance flown did not arrive everywhere");
        }

        [UnityTest]
        public IEnumerator Socket_SwapsAndGivesBack_AndTheSwitchChangesTheTrigger()
        {
            yield return StartMission(m_ServerNetworkManager, m_ClientNetworkManagers[0]);
            var builder = HostCopyOf(m_ClientNetworkManagers[0]);

            yield return Use(builder, "crate_S");
            yield return Use(builder, "socket_0_1");
            yield return WaitForTokens(0, "LSL...");
            Assert.That(builder.CarriedToken, Is.EqualTo('A'), "the replaced token ends up in the hand");
            yield return Use(builder, "crate_S");
            Assert.That(builder.IsCarrying, Is.False, "a crate takes any token back");
            yield return Use(builder, "socket_0_0");
            yield return WaitForTokens(0, ".SL...");
            Assert.That(builder.CarriedToken, Is.EqualTo('L'));
            Assert.That(_session.LiveTokens, Is.EqualTo(1));

            yield return Use(builder, "switch_0");
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm => LinkOf(nm).TriggerOf(0) == TriggerKind.Special));
            AssertOnTimeout("the new trigger did not arrive everywhere");
        }

        [UnityTest]
        public IEnumerator StartShip_FourthGondolaIsOutOfOrder_AndEveryPlaceToStandHasAFloor()
        {
            yield return StartMission(m_ServerNetworkManager, m_ClientNetworkManagers[0]);
            yield return null;
            var room = CrewRoom.Active;
            Assert.That(room.TryGetInteractable("socket_0_5", out var open) && open.isActiveAndEnabled, Is.True);
            Assert.That(room.TryGetInteractable("socket_0_6", out var closed) && !closed.isActiveAndEnabled, Is.True);
            Assert.That(room.TryGetInteractable("switch_3", out var missing) && !missing.isActiveAndEnabled, Is.True);
            Assert.That(closed.IsInRange(closed.AnchorPosition, 1f), Is.False);
            Physics.SyncTransforms();
            foreach (var place in Object.FindObjectsByType<Interactable>()) AssertFloor(place.AnchorPosition, place.InteractionId);
            for (var i = 0; i < room.SpawnPointCount; i++) AssertFloor(room.SpawnPoint(i).position, $"spawn {i}");
            AssertFloor(room.RespawnPosition(0), "respawn");
        }

        [UnityTest]
        public IEnumerator PilotCatchesCargo_BatteryLandsOnTheStern_AndIsCarriedToTheMachineRoom()
        {
            var pilot = m_ClientNetworkManagers[0];
            var engineer = m_ClientNetworkManagers[1];
            yield return StartMission(pilot, engineer);
            var notices = 0;
            foreach (var nm in m_NetworkManagers) LinkOf(nm).CargoCaught += () => notices++;

            LinkOf(engineer).ReportCargoCaught();
            var runner = new PilotRunner(LinkOf(pilot));
            runner.Sim.AddCargo(runner.Sim.ShipPosition);
            runner.Tick(0.02f, default);
            yield return WaitForConditionOrTimeOut(() => notices == 3 && m_NetworkManagers.All(nm => BatteriesSeenBy(nm) == 1));
            AssertOnTimeout("the battery did not appear once everywhere");
            yield return WaitWithoutClientCopies(2f);
            Assert.That(_session.LiveBatteries, Is.EqualTo(1), "only the pilot can catch cargo, and it stays on the ship");
            var battery = m_ServerNetworkManager.SpawnManager.SpawnedObjectsList.First(o => o.TryGetComponent(out CrewBattery _));
            Assert.That(new Vector2(battery.transform.position.x, battery.transform.position.z + 10.4f).magnitude, Is.LessThan(2.3f), $"{battery.transform.position}");
            Assert.That(battery.transform.position.y, Is.EqualTo(0f).Within(0.4f));

            var carrier = HostCopyOf(engineer);
            var spot = new Vector3(battery.transform.position.x, 0f, battery.transform.position.z);
            carrier.SendTeleport(spot, 0f);
            yield return WaitForConditionOrTimeOut(() => (carrier.transform.position - spot).magnitude < 0.3f);
            AssertOnTimeout("nobody got to the battery");
            _session.HandlePickUp(carrier, battery.NetworkObjectId);
            Assert.That(carrier.IsCarrying, Is.True);
            _session.HandleUse(carrier);
            yield return Use(carrier, "propeller_0_0");
            Assert.That(carrier.IsCarrying, Is.True, "a battery is no drink and no token");
            yield return Use(carrier, "machine_room");
            Assert.That(carrier.IsCarrying, Is.False);
            Assert.That(_session.LiveBatteries, Is.EqualTo(0));
            yield return Use(carrier, "machine_room");
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm => LinkOf(nm).Batteries == 1));
            AssertOnTimeout("the machine room does not count one battery everywhere");
        }

        [UnityTest]
        public IEnumerator PropellerTokens_ReachThePilot_AndAHitThrowsThemOntoTheStern()
        {
            var pilot = m_ClientNetworkManagers[0];
            yield return StartMission(pilot, m_ClientNetworkManagers[1]);
            var builder = HostCopyOf(m_ClientNetworkManagers[1]);
            yield return Use(builder, "crate_A");
            yield return Use(builder, "propeller_1_2");
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm => LinkOf(nm).PropellerTokensOf(1) == "..A"));
            AssertOnTimeout("the propeller's tokens did not arrive everywhere");
            Assert.That(CrewRoom.Active.TryGetInteractable("propeller_1_3", out var covered) && !covered.isActiveAndEnabled, Is.True);

            var runner = new PilotRunner(LinkOf(pilot));
            runner.Tick(0.02f, new PilotInput { Primary = true });
            Assert.That(runner.Sim.Shots.Single().Damage, Is.GreaterThan(10f));

            foreach (var nm in m_ClientNetworkManagers) Assert.That(BatteriesSeenBy(nm), Is.EqualTo(0));
            for (var socket = 0; socket < 3; socket++)
            {
                _session.HostSpillToken(Loadout.MaxSlots + socket % 2, socket, 'L');
            }
            yield return WaitWithoutClientCopies(2f);
            Assert.That(_session.LiveTokens, Is.EqualTo(3), "knocked-out tokens fell off the stern");
        }

        private static int BatteriesSeenBy(NetworkManager networkManager) =>
            networkManager.SpawnManager.SpawnedObjectsList.Count(o => o.TryGetComponent(out CrewBattery _));

        /// <summary>
        /// All instances share one physics scene here: the clients' copies of loose items would push the host's
        /// around. Every frame, because releasing an item switches its collider on again.
        /// </summary>
        private IEnumerator WaitWithoutClientCopies(float seconds)
        {
            for (var end = Time.time + seconds; Time.time < end;)
            {
                foreach (var nm in m_ClientNetworkManagers)
                {
                    foreach (var copy in nm.SpawnManager.SpawnedObjectsList.Where(o => o.TryGetComponent(out CrewCan _)))
                        foreach (var part in copy.GetComponentsInChildren<Collider>()) part.enabled = false;
                }
                yield return null;
            }
        }

        /// <summary>The point of the layout: a token thrown across the gap saves the walk over the bridge.</summary>
        [UnityTest]
        public IEnumerator TokenThrownFromTheMainDeck_StaysOnTheGondola([Values(0, 1, 2)] int slot, [Values(0, 5)] int socket)
        {
            yield return StartMission(m_ServerNetworkManager, m_ClientNetworkManagers[0]);
            var thrower = HostCopyOf(m_ClientNetworkManagers[0]);
            Assert.That(CrewRoom.Active.TryGetInteractable($"socket_{slot}_{socket}", out var target), Is.True);
            yield return Use(thrower, slot == 1 ? "crate_X" : "crate_A");
            var side = Mathf.Sign(target.AnchorPosition.x);
            // At the railing, up to 3 m from the middle of the ship: about 5 m away. Longer throws fall short.
            var spot = new Vector3(side * 4.6f, 0f, Mathf.Clamp(target.AnchorPosition.z, -3f, 3f));
            thrower.SendTeleport(spot, 0f);
            yield return WaitForConditionOrTimeOut(() => (thrower.transform.position - spot).magnitude < 0.3f);
            AssertOnTimeout("the thrower is not at the railing");
            var hand = thrower.transform.position + Vector3.up * (thrower.HoldPoint.position.y - thrower.transform.position.y);
            var token = m_ServerNetworkManager.SpawnManager.SpawnedObjectsList.First(o => o.TryGetComponent(out CrewToken _)).transform;
            _session.HandleThrow(thrower, hand, target.AnchorPosition - spot);
            yield return WaitWithoutClientCopies(2.5f);
            Assert.That(token != null, Is.True, "the token fell off the ship");
            Assert.That(token.position.y, Is.GreaterThan(target.AnchorPosition.y - 0.1f));
            Assert.That(side * token.position.x, Is.GreaterThan(7.6f), $"it did not get across: {token.position}");
            Assert.That(CrewRoom.Active.FindNearestInteractable(token.position, 2.5f, new HandContent(true, 'A')).InteractionId, Does.StartWith($"socket_{slot}_"), $"it came to rest at {token.position}");
        }

        private static void AssertFloor(Vector3 position, string what)
        {
            Assert.That(Physics.Raycast(position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.5f), Is.True, $"no floor at {what}");
            Assert.That(hit.point.y, Is.EqualTo(position.y).Within(0.03f), what);
        }

        [UnityTest]
        public IEnumerator UpgradedShip_RepairedGondolaAndLargerNiche_WorkOverTheNetwork()
        {
            var config = LinkOf(m_ServerNetworkManager).Tuning.Pilot;
            var original = config.StartLoadout;
            config.StartLoadout = new[]
            {
                new SlotConfig { Trigger = TriggerKind.Primary, Tokens = "LAL", Sockets = 8 }, original[1], original[2],
                new SlotConfig { Trigger = TriggerKind.Special, Tokens = "LA" },
            };
            try
            {
                yield return StartMission(m_ClientNetworkManagers[0], m_ClientNetworkManagers[1]);
                yield return null;
                var builder = HostCopyOf(m_ClientNetworkManagers[1]);
                yield return Use(builder, "crate_L");
                yield return Use(builder, "socket_3_2");
                yield return WaitForTokens(3, "LAL...");
                yield return Use(builder, "crate_A");
                yield return Use(builder, "socket_0_7");
                yield return WaitForTokens(0, "LAL....A");

                var runner = new PilotRunner(LinkOf(m_ClientNetworkManagers[0]));
                runner.Tick(0.02f, new PilotInput { Special = true });
                Assert.That(runner.Sim.Shots.Count, Is.EqualTo(1), "the fourth slot fires");
            }
            finally
            {
                config.StartLoadout = original;
            }
        }

        [UnityTest]
        public IEnumerator HitOnTheHull_KnocksATokenOntoTheDeck_AShieldedOneDoesNot()
        {
            var pilot = m_ClientNetworkManagers[0];
            yield return StartMission(pilot, m_ClientNetworkManagers[1]);
            string AllTokens(NetworkManager nm) => LinkOf(nm).TokensOf(0) + LinkOf(nm).TokensOf(1) + LinkOf(nm).TokensOf(2);
            var before = SequenceMatcher.TokenCount(AllTokens(m_ServerNetworkManager));
            var hits = 0;
            LinkOf(m_ClientNetworkManagers[1]).ShipHit += _ => hits++;

            LinkOf(pilot).ReportHit(absorbed: true);
            yield return WaitForConditionOrTimeOut(() => hits == 1);
            AssertOnTimeout("the engineer did not hear of the hit");
            Assert.That(_session.LiveTokens, Is.EqualTo(0));

            for (var i = 0; i < LinkOf(pilot).Tuning.HitsPerLostToken; i++) LinkOf(pilot).ReportHit(absorbed: false);
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm =>
                SequenceMatcher.TokenCount(AllTokens(nm)) == before - 1
                && nm.SpawnManager.SpawnedObjectsList.Count(o => o.TryGetComponent(out CrewToken t) && t.Symbol != TokenDefinition.Empty) == 1));
            AssertOnTimeout("the knocked-out token is not on the deck everywhere");

            // It has to land where someone can pick it up.
            yield return new WaitForSeconds(1.5f);
            Assert.That(_session.LiveTokens, Is.EqualTo(1), "the token fell off the deck");
        }

        [UnityTest]
        public IEnumerator OnlyThePilot_CanReport()
        {
            yield return StartMission(m_ClientNetworkManagers[0], m_ClientNetworkManagers[1]);
            LinkOf(m_ClientNetworkManagers[1]).ReportStatus(new PilotStatus { Outcome = MissionOutcome.ShipLost });
            LinkOf(m_ClientNetworkManagers[1]).ReportHit(absorbed: false);
            LinkOf(m_ClientNetworkManagers[0]).ReportStatus(new PilotStatus { Hull = 7 });
            yield return WaitForConditionOrTimeOut(() => LinkOf(m_ServerNetworkManager).Status.Hull == 7);
            AssertOnTimeout("the pilot's report did not arrive");
            yield return new WaitForSeconds(0.2f);
            Assert.That(LinkOf(m_ServerNetworkManager).Status.Outcome, Is.EqualTo(MissionOutcome.Flying));
            Assert.That(_session.LiveTokens, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator EveryoneButThePilotWalks_AndAPilotLeavingEndsTheMission()
        {
            var pilot = m_ClientNetworkManagers[0];
            yield return StartMission(pilot, m_ClientNetworkManagers[1]);
            foreach (var nm in m_NetworkManagers)
            {
                Assert.That(CrewSession.For(nm).IsWalking(pilot.LocalClientId), Is.False);
                Assert.That(CrewSession.For(nm).IsWalking(m_ClientNetworkManagers[1].LocalClientId), Is.True);
                Assert.That(CrewSession.For(nm).IsWalking(m_ServerNetworkManager.LocalClientId), Is.True, "extra players help on the deck");
            }
            var remaining = m_ClientNetworkManagers[1];
            yield return StopOneClient(pilot);
            yield return WaitForConditionOrTimeOut(() => _session.State == FlowState.Returning && !LinkOf(remaining).Info.Running);
            AssertOnTimeout("the mission went on without a pilot");
        }

        [UnityTest]
        public IEnumerator LostShip_EndsTheMission_AfterTheResultWasShown()
        {
            var pilot = m_ClientNetworkManagers[0];
            yield return StartMission(pilot, m_ClientNetworkManagers[1]);
            LinkOf(pilot).ReportStatus(new PilotStatus { Outcome = MissionOutcome.ShipLost });
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm => LinkOf(nm).Status.Outcome == MissionOutcome.ShipLost));
            AssertOnTimeout("the result did not arrive everywhere");
            Assert.That(_session.State, Is.EqualTo(FlowState.InMission));
            Time.timeScale = 10f;
            yield return WaitForConditionOrTimeOut(() => _session.State == FlowState.Returning);
            Time.timeScale = 1f;
            AssertOnTimeout("the crew did not go back");
        }
    }
#endif
}
