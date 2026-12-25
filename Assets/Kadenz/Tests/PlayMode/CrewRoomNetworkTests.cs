using System.Collections;
using Kadenz.Core;
using Kadenz.Hub;
using Kadenz.Net;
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
    /// Acceptance 10: host + 2 clients with the real player and session prefabs and the real crew room.
    /// Players are moved by host-sent teleports and an owner-side dash, so every check goes through
    /// the actual replication path.
    /// </summary>
#if UNITY_EDITOR
    public class CrewRoomNetworkTests : NetcodeIntegrationTest
    {
        private const string PlayerPrefabPath = "Assets/Kadenz/Prefabs/PF_CrewPlayer.prefab";
        private const string SessionPrefabPath = "Assets/Kadenz/Prefabs/PF_CrewSession.prefab";
        private const string CanPrefabPath = "Assets/Kadenz/Prefabs/PF_Can.prefab";
        private const string TrashPrefabPath = "Assets/Kadenz/Prefabs/PF_Trash.prefab";
        private const int TestMaxCans = 3;
        private const string TuningPath = "Assets/Kadenz/Settings/HubTuning.asset";

        private GameObject _playerPrefab;
        private GameObject _sessionPrefab;
        private GameObject _canPrefab;
        private GameObject _trashPrefab;
        private HubTuning _tuning;
        private CrewSession _serverSession;

        protected override int NumberOfClients => 2;

        protected override void OnOneTimeSetup()
        {
            _playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            _sessionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SessionPrefabPath);
            _canPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanPrefabPath);
            _trashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrashPrefabPath);
            // A long countdown keeps the flow in Counting while the tests look at it (no mission scene load).
            _tuning = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HubTuning>(TuningPath));
            _tuning.CountdownSeconds = 60f;
            // No cooldown and a small cap, so the vending test can hit the cap quickly.
            _tuning.VendingCooldown = 0f;
            _tuning.MaxCans = TestMaxCans;
            // Cans just drop out of the slot, except in the lob tests, which turn the lob on.
            _tuning.VendingLobTime = 0f;
        }

        protected override void OnOneTimeTearDown()
        {
            Object.DestroyImmediate(_tuning);
        }

        protected override void OnServerAndClientsCreated()
        {
            foreach (var networkManager in m_NetworkManagers)
            {
                // The framework's own default player prefab stays registered (it exists in the scene),
                // but our crew player is spawned for every connection.
                networkManager.AddNetworkPrefab(m_PlayerPrefab);
                networkManager.NetworkConfig.PlayerPrefab = _playerPrefab;
                networkManager.AddNetworkPrefab(_playerPrefab);
                networkManager.AddNetworkPrefab(_sessionPrefab);
                networkManager.AddNetworkPrefab(_canPrefab);
                networkManager.AddNetworkPrefab(_trashPrefab);
            }
        }

        protected override IEnumerator OnServerAndClientsConnected()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.CrewRoom, LoadSceneMode.Additive);
            Assert.That(CrewRoom.Active, Is.Not.Null, "crew room scene did not load");

            var instance = Object.Instantiate(_sessionPrefab).GetComponent<NetworkObject>();
            instance.GetComponent<CrewSession>().SetTuningForTests(_tuning);
            SpawnObjectInstance(instance, m_ServerNetworkManager);
            _serverSession = instance.GetComponent<CrewSession>();

            yield return WaitForConditionOrTimeOut(() =>
                System.Array.TrueForAll(m_ClientNetworkManagers, nm => CrewSession.For(nm) != null));
            AssertOnTimeout("clients did not receive the crew session");

            _serverSession.OnCrewRoomLoaded();
            yield return WaitForConditionOrTimeOut(AllPlayersAtSpawnPoints);
            AssertOnTimeout("players were not placed at their spawn points");
        }

        protected override IEnumerator OnTearDown()
        {
            RestoreCanOnCanCollisions();
            var scene = SceneManager.GetSceneByName(SceneNames.CrewRoom);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        private bool AllPlayersAtSpawnPoints()
        {
            var room = CrewRoom.Active;
            foreach (var player in CrewPlayer.AllFor(m_ServerNetworkManager))
            {
                if (player.Slot < 0) return false;
                var offset = player.transform.position - room.SpawnPoint(player.Slot).position;
                offset.y = 0f;
                if (offset.magnitude > 0.3f) return false;
            }
            return CrewPlayer.AllFor(m_ServerNetworkManager).Count == NumberOfClients + 1;
        }

        private ulong ClientId(int index) => m_ClientNetworkManagers[index].LocalClientId;

        private CrewPlayer ServerCopyOf(ulong playerId) => CrewPlayer.FindFor(m_ServerNetworkManager, playerId);

        private static Vector3 ZoneCenter(Role role) => CrewRoom.Active.ZoneFor(role).Anchor.position;

        private IEnumerator OccupyBothZones()
        {
            ServerCopyOf(ClientId(0)).SendTeleport(ZoneCenter(Role.Engineer), 0f);
            ServerCopyOf(ClientId(1)).SendTeleport(ZoneCenter(Role.Pilot), 0f);
            yield return WaitForConditionOrTimeOut(() =>
                _serverSession.State == FlowState.Counting
                && _serverSession.OccupantOf(Role.Engineer) == ClientId(0)
                && _serverSession.OccupantOf(Role.Pilot) == ClientId(1));
            AssertOnTimeout($"host did not start the countdown (state {_serverSession.State}, " +
                            $"engineer {_serverSession.OccupantOf(Role.Engineer)}, pilot {_serverSession.OccupantOf(Role.Pilot)})");
        }

        [UnityTest]
        public IEnumerator PlayersSpawn_WithDistinctSlots_OnEveryInstance()
        {
            foreach (var networkManager in m_NetworkManagers)
            {
                var players = CrewPlayer.AllFor(networkManager);
                Assert.That(players.Count, Is.EqualTo(3), $"{networkManager.name} sees {players.Count} players");
            }

            yield return WaitForConditionOrTimeOut(() =>
            {
                foreach (var networkManager in m_ClientNetworkManagers)
                {
                    foreach (var serverCopy in CrewPlayer.AllFor(m_ServerNetworkManager))
                    {
                        var clientCopy = CrewPlayer.FindFor(networkManager, serverCopy.PlayerId);
                        if (clientCopy == null || clientCopy.Slot != serverCopy.Slot) return false;
                    }
                }
                return true;
            });
            AssertOnTimeout("slots did not replicate");

            var slots = new System.Collections.Generic.HashSet<int>();
            foreach (var player in CrewPlayer.AllFor(m_ServerNetworkManager)) slots.Add(player.Slot);
            Assert.That(slots, Is.EquivalentTo(new[] { 0, 1, 2 }));
        }

        [UnityTest]
        public IEnumerator BothZonesOccupied_StartsCountdown_SeenByBothClients()
        {
            yield return OccupyBothZones();

            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_ClientNetworkManagers, nm =>
            {
                var session = CrewSession.For(nm);
                return session.State == FlowState.Counting
                    && session.Countdown > 0f
                    && session.OccupantOf(Role.Engineer) == ClientId(0)
                    && session.OccupantOf(Role.Pilot) == ClientId(1);
            }));
            AssertOnTimeout("clients did not see the countdown and the occupants");
        }

        [UnityTest]
        public IEnumerator LeavingZone_CancelsCountdown_OnHostAndClients()
        {
            yield return OccupyBothZones();

            ServerCopyOf(ClientId(1)).SendTeleport(Vector3.zero, 0f);

            yield return WaitForConditionOrTimeOut(() =>
                _serverSession.State == FlowState.Idle && _serverSession.OccupantOf(Role.Pilot) == CrewSession.NoPlayer
                && CrewSession.For(m_ClientNetworkManagers[0]).State == FlowState.Idle);
            AssertOnTimeout("leaving the zone did not cancel the countdown");
        }

        [UnityTest]
        public IEnumerator ClientDisconnect_DuringCountdown_CancelsAndFreesZone()
        {
            yield return OccupyBothZones();
            var remaining = m_ClientNetworkManagers[0];

            yield return StopOneClient(m_ClientNetworkManagers[1]);

            yield return WaitForConditionOrTimeOut(() =>
                _serverSession.State == FlowState.Idle
                && _serverSession.OccupantOf(Role.Pilot) == CrewSession.NoPlayer
                && _serverSession.OccupantOf(Role.Engineer) == remaining.LocalClientId
                && CrewSession.For(remaining).State == FlowState.Idle);
            AssertOnTimeout("disconnect did not cancel the countdown or free the zone");
        }

        [UnityTest]
        public IEnumerator DashIntoZoneOccupant_KnocksThemOut_AndFreesZone()
        {
            var target = ClientId(1);
            var dasher = ClientId(0);
            var pilotZone = ZoneCenter(Role.Pilot);

            ServerCopyOf(target).SendTeleport(pilotZone, 0f);
            ServerCopyOf(dasher).SendTeleport(pilotZone + new Vector3(0f, 0f, 1.6f), 180f);
            yield return WaitForConditionOrTimeOut(() =>
                _serverSession.OccupantOf(Role.Pilot) == target
                && (ServerCopyOf(dasher).transform.position - (pilotZone + new Vector3(0f, 0f, 1.6f))).magnitude < 0.3f);
            AssertOnTimeout("setup: target not in the pilot zone or dasher not in place");

            var ownerCopy = CrewPlayer.FindFor(m_ClientNetworkManagers[0], dasher);
            // Dash towards open floor: behind the zone on the other side stands the cockpit lift, which would stop the knockback.
            Assert.That(ownerCopy.TryDash(Vector3.back), Is.True, "owner could not dash");

            var sawStagger = false;
            yield return WaitForConditionOrTimeOut(() =>
            {
                sawStagger |= ServerCopyOf(target).IsStaggered;
                return sawStagger && _serverSession.OccupantOf(Role.Pilot) != target;
            });
            AssertOnTimeout($"bump did not knock the occupant out (staggered seen: {sawStagger}, pilot {_serverSession.OccupantOf(Role.Pilot)})");

            var area = CrewRoom.Active.ZoneFor(Role.Pilot).Area;
            Assert.That(area.Contains(ServerCopyOf(target).FloorPosition), Is.False);
        }

        private static int CansSeenBy(NetworkManager networkManager)
        {
            var count = 0;
            foreach (var spawned in networkManager.SpawnManager.SpawnedObjectsList)
            {
                if (spawned.GetComponent<Can>() != null) count++;
            }
            return count;
        }

        [UnityTest]
        public IEnumerator VendingMachine_DispensesCan_SeenByClients_AndCapped()
        {
            var user = ServerCopyOf(ClientId(0));
            CrewRoom.Active.TryGetInteractable("vending_machine", out var machine);
            Assert.That(machine, Is.Not.Null, "crew room has no vending machine");
            user.SendTeleport(machine.AnchorPosition, 90f);
            yield return WaitForConditionOrTimeOut(() => (user.transform.position - machine.AnchorPosition).magnitude < 0.3f);
            AssertOnTimeout("user did not reach the vending machine");

            _serverSession.HandleInteract(user, "vending_machine");
            yield return WaitForConditionOrTimeOut(() =>
                System.Array.TrueForAll(m_ClientNetworkManagers, nm => CansSeenBy(nm) == 1));
            AssertOnTimeout("clients did not see the dispensed can");

            for (var i = 0; i < TestMaxCans + 3; i++)
            {
                _serverSession.HandleInteract(user, "vending_machine");
                Assert.That(_serverSession.LiveCans, Is.LessThanOrEqualTo(TestMaxCans));
                yield return null;
            }
            Assert.That(_serverSession.LiveCans, Is.EqualTo(TestMaxCans));
            yield return WaitForConditionOrTimeOut(() =>
                CansSeenBy(m_ServerNetworkManager) == TestMaxCans
                && System.Array.TrueForAll(m_ClientNetworkManagers, nm => CansSeenBy(nm) == TestMaxCans));
            AssertOnTimeout($"can cap not respected on every instance (host sees {CansSeenBy(m_ServerNetworkManager)})");
        }

        private static int CountSeenBy<T>(NetworkManager networkManager) where T : Component
        {
            var count = 0;
            foreach (var spawned in networkManager.SpawnManager.SpawnedObjectsList)
            {
                if (spawned.GetComponent<T>() != null) count++;
            }
            return count;
        }

        [UnityTest]
        public IEnumerator Can_PickUpDropAndDrink_SeenByEveryone_TrashDisappears()
        {
            var user = ServerCopyOf(ClientId(0));
            CrewRoom.Active.TryGetInteractable("vending_machine", out var machine);
            user.SendTeleport(machine.AnchorPosition, 90f);
            yield return WaitForConditionOrTimeOut(() => (user.transform.position - machine.AnchorPosition).magnitude < 0.3f);
            AssertOnTimeout("user did not reach the vending machine");
            _serverSession.HandleInteract(user, "vending_machine");
            yield return WaitForConditionOrTimeOut(() => _serverSession.LiveCans == 1);
            AssertOnTimeout("no can dispensed");

            CrewCan can = null;
            foreach (var spawned in m_ServerNetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (spawned.TryGetComponent(out CrewCan found)) can = found;
            }
            var canId = can.NetworkObjectId;
            yield return new WaitForSeconds(0.5f); // let it land next to the machine

            // Pick up: the host decides, every instance sees who carries it.
            _serverSession.HandlePickUp(user, canId);
            Assert.That(user.IsCarrying, Is.True, "host refused the pickup");
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_ClientNetworkManagers, nm =>
                CrewPlayer.FindFor(nm, user.PlayerId).IsCarrying
                && nm.SpawnManager.SpawnedObjects[canId].GetComponent<CrewCan>().Holder == user.PlayerId));
            AssertOnTimeout("clients did not see the can being carried");

            // Drop: free again everywhere.
            _serverSession.HandleDrop(user, user.HoldPoint.position);
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_ClientNetworkManagers, nm =>
                !CrewPlayer.FindFor(nm, user.PlayerId).IsCarrying
                && !nm.SpawnManager.SpawnedObjects[canId].GetComponent<CrewCan>().IsHeld));
            AssertOnTimeout("clients still see the can carried after the drop");

            // Drink: the can is gone, a crushed can appears and then disappears by itself.
            yield return new WaitForSeconds(0.3f);
            _serverSession.HandlePickUp(user, canId);
            Assert.That(user.IsCarrying, Is.True, "could not pick the dropped can up again");
            _serverSession.HandleUse(user);
            Assert.That(_serverSession.LiveCans, Is.EqualTo(0));
            Assert.That(_serverSession.LiveTrash, Is.EqualTo(1));
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_ClientNetworkManagers, nm =>
                CountSeenBy<Trash>(nm) == 1 && CountSeenBy<Can>(nm) == 0 && !CrewPlayer.FindFor(nm, user.PlayerId).IsCarrying));
            AssertOnTimeout("clients did not see the can turn into trash");

            var timeout = new TimeoutHelper(_tuning.TrashLifetime + 2f);
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_NetworkManagers, nm => CountSeenBy<Trash>(nm) == 0), timeout);
            Assert.That(timeout.TimedOut, Is.False, "trash did not disappear");
        }

        [UnityTest]
        public IEnumerator Can_Thrown_FliesAlongFacing_SeenByEveryone()
        {
            var user = ServerCopyOf(ClientId(0));
            CrewRoom.Active.TryGetInteractable("vending_machine", out var machine);
            user.SendTeleport(machine.AnchorPosition, 90f);
            yield return WaitForConditionOrTimeOut(() => (user.transform.position - machine.AnchorPosition).magnitude < 0.3f);
            AssertOnTimeout("user did not reach the vending machine");
            _serverSession.HandleInteract(user, "vending_machine");
            yield return WaitForConditionOrTimeOut(() => _serverSession.LiveCans == 1);
            AssertOnTimeout("no can dispensed");

            CrewCan can = null;
            foreach (var spawned in m_ServerNetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (spawned.TryGetComponent(out CrewCan found)) can = found;
            }
            var canId = can.NetworkObjectId;
            yield return new WaitForSeconds(0.5f);
            _serverSession.HandlePickUp(user, canId);
            Assert.That(user.IsCarrying, Is.True, "host refused the pickup");

            // Thrown away from the machine, into the room.
            var hand = user.HoldPoint.position;
            _serverSession.HandleThrow(user, hand, Vector3.left);
            Assert.That(user.IsCarrying, Is.False, "still carrying after the throw");
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_NetworkManagers, nm =>
            {
                var seen = nm.SpawnManager.SpawnedObjects[canId].transform.position;
                return !nm.SpawnManager.SpawnedObjects[canId].GetComponent<CrewCan>().IsHeld && hand.x - seen.x > 2.5f;
            }));
            AssertOnTimeout("the thrown can did not fly at least 2.5 m along the facing on every instance");
            Assert.That(Mathf.Abs(can.transform.position.z - hand.z), Is.LessThan(1f), "can left the throw line");
        }

        private CrewCan _givenCan;

        /// <summary>Gets a fresh can from the vending machine into <paramref name="user"/>'s hands (in <see cref="_givenCan"/>).</summary>
        private IEnumerator GiveCanAtMachine(CrewPlayer user)
        {
            CrewRoom.Active.TryGetInteractable("vending_machine", out var machine);
            user.SendTeleport(machine.AnchorPosition, 90f);
            yield return WaitForConditionOrTimeOut(() => (user.transform.position - machine.AnchorPosition).magnitude < 0.3f);
            AssertOnTimeout("user did not reach the vending machine");
            var before = _serverSession.LiveCans;
            _serverSession.HandleInteract(user, "vending_machine");
            yield return WaitForConditionOrTimeOut(() => _serverSession.LiveCans == before + 1);
            AssertOnTimeout("no can dispensed");
            _givenCan = null;
            foreach (var spawned in m_ServerNetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (spawned.TryGetComponent(out CrewCan found) && !found.IsHeld) _givenCan = found;
            }
            yield return new WaitForSeconds(0.5f);
            _serverSession.HandlePickUp(user, _givenCan.NetworkObjectId);
            Assert.That(user.IsCarrying, Is.True, "host refused the pickup");
        }

        /// <summary>Puts <paramref name="target"/> <paramref name="distance"/> m west of the thrower, facing them.</summary>
        private IEnumerator PlaceInLine(CrewPlayer thrower, CrewPlayer target, float distance)
        {
            var spot = thrower.transform.position + Vector3.left * distance;
            target.SendTeleport(spot, 90f);
            yield return WaitForConditionOrTimeOut(() => (target.transform.position - spot).magnitude < 0.3f);
            AssertOnTimeout("target did not reach its spot");
            yield return new WaitForSeconds(0.2f);
        }

        [UnityTest]
        public IEnumerator ThrownCan_HitsPlayer_StaggersThem_SeenByEveryone()
        {
            var thrower = ServerCopyOf(ClientId(0));
            var target = ServerCopyOf(ClientId(1));
            yield return GiveCanAtMachine(thrower);
            yield return PlaceInLine(thrower, target, 2f);

            _serverSession.HandleThrow(thrower, thrower.HoldPoint.position, Vector3.left);
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_NetworkManagers, nm =>
                CrewPlayer.FindFor(nm, target.PlayerId).IsStaggered));
            AssertOnTimeout("the hit player was not staggered on every instance");
            Assert.That(target.IsCarrying, Is.False, "a hit must not end in a catch");
            Assert.That(thrower.IsStaggered, Is.False, "the thrower was hit by their own can");
        }

        [UnityTest]
        public IEnumerator ThrownCan_CaughtWithEmptyHands_EndsUpInHand()
        {
            var thrower = ServerCopyOf(ClientId(0));
            var target = ServerCopyOf(ClientId(1));
            yield return GiveCanAtMachine(thrower);
            var canId = _givenCan.NetworkObjectId;
            yield return PlaceInLine(thrower, target, 2.5f);

            _serverSession.HandleThrow(thrower, thrower.HoldPoint.position, Vector3.left);
            // Press catch as a player would, when the can is close (a fixed delay failed on frame hitches:
            // the can arrived before the press and hit).
            var body = _givenCan.Prop.Body;
            yield return WaitForConditionOrTimeOut(() =>
                Vector3.Distance(Flat(body.position), Flat(target.Position)) < 1.5f || target.IsStaggered);
            AssertOnTimeout("the thrown can never came close to the catcher");
            Assert.That(target.IsStaggered, Is.False, "hit before the catch was pressed");
            _serverSession.HandleCatch(target);
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_NetworkManagers, nm =>
            {
                var seen = CrewPlayer.FindFor(nm, target.PlayerId);
                return seen.IsCarrying && seen.CarriedObjectId == canId;
            }));
            AssertOnTimeout("the catcher does not hold the can on every instance");
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_NetworkManagers, nm =>
                CrewPlayer.FindFor(nm, target.PlayerId).IsCatchFlyoutPlaying));
            AssertOnTimeout("the catch flyout did not show on every instance");
            Assert.That(target.IsStaggered, Is.False, "a catch must not stagger");
        }

        private const float TestLobTime = 0.9f;

        private int _smallPropLayer = -1;
        private bool _smallPropSelfIgnored;

        // Host and clients share one physics scene in these tests (in the game each has its own). The clients'
        // kinematic copies of a can, trailing the host's can, would shove it off a slow lob; cans never
        // collide with each other during a lob in the game, so the lob tests switch can-on-can contacts off.
        private void IgnoreCanOnCanCollisions()
        {
            _smallPropLayer = LayerMask.NameToLayer("SmallProp");
            Assert.That(_smallPropLayer, Is.GreaterThanOrEqualTo(0), "SmallProp layer missing");
            _smallPropSelfIgnored = Physics.GetIgnoreLayerCollision(_smallPropLayer, _smallPropLayer);
            Physics.IgnoreLayerCollision(_smallPropLayer, _smallPropLayer, true);
        }

        private void RestoreCanOnCanCollisions()
        {
            if (_smallPropLayer < 0) return;
            Physics.IgnoreLayerCollision(_smallPropLayer, _smallPropLayer, _smallPropSelfIgnored);
            _smallPropLayer = -1;
        }

        private IEnumerator LobCanAt(CrewPlayer user)
        {
            IgnoreCanOnCanCollisions();
            CrewRoom.Active.TryGetInteractable("vending_machine", out var machine);
            user.SendTeleport(machine.AnchorPosition, 90f);
            yield return WaitForConditionOrTimeOut(() => (user.transform.position - machine.AnchorPosition).magnitude < 0.3f);
            AssertOnTimeout("user did not reach the vending machine");
            _tuning.VendingLobTime = TestLobTime;
            _serverSession.HandleInteract(user, "vending_machine");
            _tuning.VendingLobTime = 0f;
            Assert.That(_serverSession.LiveCans, Is.GreaterThan(0), "no can dispensed");
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private CrewCan LooseCanOnHost()
        {
            foreach (var spawned in m_ServerNetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (spawned.TryGetComponent(out CrewCan can) && !can.IsHeld) return can;
            }
            Assert.Fail("no loose can on the host");
            return null;
        }

        [UnityTest]
        public IEnumerator VendingMachine_LobbedCan_CaughtWithThrow_EndsUpInHand()
        {
            var user = ServerCopyOf(ClientId(0));
            yield return LobCanAt(user);
            var can = LooseCanOnHost();
            // Press catch as a player would: when the can comes down just above the head.
            yield return WaitForConditionOrTimeOut(() =>
                can.Prop.Body.linearVelocity.y < 0f && can.Prop.Body.position.y < _tuning.PlayerHeight + 0.6f);
            AssertOnTimeout("the lobbed can never came down towards the user");
            _serverSession.HandleCatch(user);
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_NetworkManagers, nm =>
                CrewPlayer.FindFor(nm, user.PlayerId).IsCarrying));
            AssertOnTimeout("the user did not catch the lobbed can on every instance");
            Assert.That(user.IsStaggered, Is.False, "a catch must not stagger");
        }

        [UnityTest]
        public IEnumerator FlyingCan_CannotBePickedUp_AndCatchHintMeansThePressWorks()
        {
            var user = ServerCopyOf(ClientId(0));
            var owner = CrewPlayer.FindFor(m_ClientNetworkManagers[0], user.PlayerId);
            yield return LobCanAt(user);
            var can = LooseCanOnHost();
            _serverSession.HandlePickUp(user, can.NetworkObjectId);
            Assert.That(user.IsCarrying, Is.False, "picked a flying can out of the air");
            Assert.That(owner.CanCatchNow, Is.False, "the hint shows before a press would work");

            yield return WaitForConditionOrTimeOut(() => owner.CanCatchNow || user.IsStaggered);
            AssertOnTimeout("the catch hint never showed on the owner's client");
            Assert.That(user.IsStaggered, Is.False, "hit before the hint showed");
            Assert.That(owner.InteractHint, Is.Null, "something else is offered while the can can be caught");
            // Pressed at the very start of the hint: the earliest press it promises to work.
            Assert.That(owner.TryCatch(), Is.True, "the press was refused");
            yield return WaitForConditionOrTimeOut(() => user.IsCarrying || user.IsStaggered);
            AssertOnTimeout("the can never arrived");
            Assert.That(user.IsCarrying, Is.True, "pressing catch when the hint showed did not catch the can");
            yield return WaitForConditionOrTimeOut(() => !owner.CanCatchNow);
            AssertOnTimeout("the hint stayed after the catch");
        }

        [UnityTest]
        public IEnumerator VendingMachine_LobbedCan_NotCaught_StaggersTheUser()
        {
            var user = ServerCopyOf(ClientId(0));
            yield return LobCanAt(user);
            var launchedAt = Time.timeAsDouble;
            yield return WaitForConditionOrTimeOut(() => user.IsStaggered);
            AssertOnTimeout("the lobbed can did not hit its user");
            // It has to come down on them, not touch them while leaving the slot next to them.
            Assert.That(Time.timeAsDouble - launchedAt, Is.GreaterThan(TestLobTime * 0.5), "hit too early");
            yield return WaitForConditionOrTimeOut(() => System.Array.TrueForAll(m_NetworkManagers, nm =>
                CrewPlayer.FindFor(nm, user.PlayerId).IsStaggered));
            AssertOnTimeout("the stagger was not seen on every instance");
            Assert.That(user.IsCarrying, Is.False, "no catch was pressed");
        }

        [UnityTest]
        public IEnumerator FallingOffBalcony_RespawnsAtElevator_SeenByOtherClient()
        {
            var faller = ClientId(0);
            var watcher = m_ClientNetworkManagers[1];
            var room = CrewRoom.Active;
            var respawn = room.RespawnPosition(ServerCopyOf(faller).Slot);

            // Just past the open edge of the balcony: nothing underneath.
            ServerCopyOf(faller).SendTeleport(new Vector3(3.5f, 0f, 6.6f), 0f);

            var watcherSawFall = false;
            yield return WaitForConditionOrTimeOut(() =>
            {
                watcherSawFall |= CrewPlayer.FindFor(watcher, faller).IsFalling;
                var serverCopy = ServerCopyOf(faller);
                var offset = serverCopy.transform.position - respawn;
                return watcherSawFall && !serverCopy.IsFalling && offset.magnitude < 0.3f;
            });
            AssertOnTimeout($"faller did not come back at the elevator (watcher saw fall: {watcherSawFall}, " +
                            $"position {ServerCopyOf(faller).transform.position}, elevator {respawn})");
        }
    }
#endif
}
