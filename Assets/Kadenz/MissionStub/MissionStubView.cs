using Kadenz.Core;
using Kadenz.Hub;
using Kadenz.Net;
using UnityEngine;

namespace Kadenz.MissionStub
{
    /// <summary>Placeholder mission: shows who is pilot and who is engineer, then the crew returns.</summary>
    public sealed class MissionStubView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer _cockpitMarker;
        [SerializeField] private Renderer _engineeringMarker;
        [SerializeField] private TextMesh _cockpitLabel;
        [SerializeField] private TextMesh _engineeringLabel;

        private GUIStyle _big;
        private GUIStyle _small;
        private MaterialPropertyBlock _block;

        private void Awake() => _block = new MaterialPropertyBlock();

        private void Update()
        {
            var session = CrewSession.Current;
            if (session == null) return;
            ShowRole(_cockpitMarker, _cockpitLabel, "COCKPIT", session.LaunchedPilot);
            ShowRole(_engineeringMarker, _engineeringLabel, "ENGINEERING", session.LaunchedEngineer);
        }

        private void ShowRole(Renderer marker, TextMesh label, string area, ulong playerId)
        {
            var player = CrewPlayer.Find(playerId);
            var color = player != null ? player.Color : Color.grey;
            marker.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            marker.SetPropertyBlock(_block);
            label.text = $"{area}\n{(player != null ? player.DisplayName : "-")}";
            label.color = color;
        }

        private void OnGUI()
        {
            var session = CrewSession.Current;
            if (session == null) return;
            EnsureStyles();

            var localId = session.LocalPlayerId;
            string you;
            if (localId == session.LaunchedPilot) you = "You are the PILOT";
            else if (localId == session.LaunchedEngineer) you = "You are the ENGINEER";
            else you = "You are watching";

            GUI.Label(new Rect(0, 30, Screen.width, 60), "MISSION (stub)", _big);
            GUI.Label(new Rect(0, 90, Screen.width, 40), you, _small);
            if (session.State == FlowState.InMission)
            {
                GUI.Label(new Rect(0, Screen.height - 80, Screen.width, 40),
                    $"Back to the crew room in {Mathf.CeilToInt(session.MissionRemaining)} s  -  crew: press E / gamepad X to return now",
                    _small);
            }
        }

        private void EnsureStyles()
        {
            if (_big != null) return;
            _big = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _big.normal.textColor = Color.white;
            _small = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            _small.normal.textColor = Color.white;
        }
    }
}
