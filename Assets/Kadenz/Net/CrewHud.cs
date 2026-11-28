using Kadenz.Core;
using Kadenz.Hub;
using Unity.Netcode;
using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>On-screen countdown and zone summary (IMGUI placeholder). Dash readiness is the dot over the player.</summary>
    public sealed class CrewHud : MonoBehaviour
    {
        [SerializeField] private NetworkManager _networkManager;

        private GUIStyle _big;
        private GUIStyle _small;
        private GUIStyle _handsTitle;
        private GUIStyle _handsButtons;

        private void Update()
        {
            // Zone visuals live in the crew room scene; feed them the replicated state every frame.
            var session = CrewSession.For(_networkManager);
            var room = CrewRoom.Active;
            if (session == null || room == null) return;
            foreach (var zone in room.Zones)
            {
                var occupant = CrewPlayer.FindFor(_networkManager, session.OccupantOf(zone.Role));
                var countdown = session.State == FlowState.Counting ? session.Countdown : -1f;
                if (occupant != null) zone.Show(occupant.DisplayName, occupant.Color, countdown);
                else zone.Show(null, Color.clear, -1f);
            }
        }

        private void OnGUI()
        {
            var session = CrewSession.For(_networkManager);
            if (session == null || !_networkManager.IsListening) return;
            EnsureStyles();
            DrawFade();

            if (session.State == FlowState.Counting)
            {
                GUI.Label(new Rect(0, 40, Screen.width, 80), $"Launch in {Mathf.CeilToInt(session.Countdown)}", _big);
            }
            else if (session.State == FlowState.Launching || session.State == FlowState.Returning)
            {
                GUI.Label(new Rect(0, 40, Screen.width, 80), session.State == FlowState.Launching ? "Launching..." : "Returning...", _big);
            }

            if (!session.PlayersActive) return;
            var local = LocalPlayer();
            var summary = $"Engineer: {NameOf(session.OccupantOf(Role.Engineer))}    Pilot: {NameOf(session.OccupantOf(Role.Pilot))}";
            if (local != null) summary = $"You are {local.DisplayName}    " + summary;
            GUI.Label(new Rect(0, Screen.height - 40, Screen.width, 30), summary, _small);

            if (local != null) DrawHands(local);
        }

        /// <summary>Bottom left: what the local player carries and the buttons to use or drop it.</summary>
        private void DrawHands(CrewPlayer local)
        {
            var item = local.CarriedItemName;
            if (item == null || local.IsFalling) return;
            var use = local.ButtonLabel(PlayerInputReader.UseAction);
            var drop = local.ButtonLabel(PlayerInputReader.DropAction);
            var toss = local.ButtonLabel(PlayerInputReader.ThrowAction);
            var box = new Rect(16, Screen.height - 120, 330, 74);
            GUI.Box(box, GUIContent.none);
            GUI.Label(new Rect(box.x + 12, box.y + 8, box.width - 24, 28), $"In hand: {item}", _handsTitle);
            GUI.Label(new Rect(box.x + 12, box.y + 40, box.width - 24, 26), $"[{use}] Drink    [{toss}] Throw    [{drop}] Drop", _handsButtons);
        }

        /// <summary>Black overlay while the local player falls out and respawns.</summary>
        private void DrawFade()
        {
            var local = LocalPlayer();
            if (local == null || local.FadeAlpha <= 0f) return;
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, local.FadeAlpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private CrewPlayer LocalPlayer() =>
            _networkManager.LocalClient?.PlayerObject != null
                ? _networkManager.LocalClient.PlayerObject.GetComponent<CrewPlayer>()
                : null;

        private string NameOf(ulong playerId)
        {
            var player = CrewPlayer.FindFor(_networkManager, playerId);
            return player != null ? player.DisplayName : "free";
        }

        private void EnsureStyles()
        {
            if (_big != null) return;
            _big = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _big.normal.textColor = Color.white;
            _small = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            _small.normal.textColor = Color.white;
            _handsTitle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            _handsTitle.normal.textColor = Color.white;
            _handsButtons = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleLeft };
            _handsButtons.normal.textColor = new Color(1f, 0.95f, 0.7f);
        }
    }
}
