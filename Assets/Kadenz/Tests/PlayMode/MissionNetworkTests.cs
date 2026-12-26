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
            foreach (var name in new[] { "PF_CrewPlayer", "PF_CrewSession", "PF_Can", "PF_Trash", "PF_Token" })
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
                CrewSession.For(nm).InMission && LinkOf(nm).Info.Running && LinkOf(nm).TokensOf(0).Length == Loadout.SocketCount));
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
            yield return WaitForTokens(0, "LALAL...");

            var seen = new Dictionary<NetworkManager, string>();
            foreach (var nm in m_NetworkManagers) LinkOf(nm).Fired += (slot, tokens, fizzled) => seen[nm] = $"{slot} {tokens} {fizzled}";

            var runner = new PilotRunner(LinkOf(pilot));
            runner.Tick(0.02f, new PilotInput { Primary = true });
            Assert.That(runner.Sim.Shots.Count, Is.EqualTo(2), "the pilot fires at once, without waiting for the host");

            yield return WaitForConditionOrTimeOut(() => seen.Count == 3);
            AssertOnTimeout("not everyone saw the slot fire");
            Assert.That(seen.Values, Is.All.EqualTo("0 LALAL... 0"));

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
            yield return WaitForTokens(0, "LSL.....");
            Assert.That(builder.CarriedToken, Is.EqualTo('A'), "the replaced token ends up in the hand");
            yield return Use(builder, "crate_S");
            Assert.That(builder.IsCarrying, Is.False, "a crate takes any token back");
            yield return Use(builder, "socket_0_0");
            yield return WaitForTokens(0, ".SL.....");
            Assert.That(builder.CarriedToken, Is.EqualTo('L'));
            Assert.That(_session.LiveTokens, Is.EqualTo(1));

            yield return Use(builder, "switch_0");
            yield return WaitForConditionOrTimeOut(() => m_NetworkManagers.All(nm => LinkOf(nm).TriggerOf(0) == TriggerKind.Special));
            AssertOnTimeout("the new trigger did not arrive everywhere");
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
