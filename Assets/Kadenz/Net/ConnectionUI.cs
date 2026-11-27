using UnityEngine;

namespace Kadenz.Net
{
    /// <summary>Debug host/join panel (IMGUI). Not a menu: slice 0 has no lobby UI.</summary>
    public sealed class ConnectionUI : MonoBehaviour
    {
        [SerializeField] private ConnectionController _connection;

        private string _address = ConnectionController.DefaultAddress;
        private string _port = ConnectionController.DefaultPort.ToString();

        private void OnGUI()
        {
            var nm = _connection.NetworkManager;
            if (!_connection.IsRunning)
            {
                GUILayout.BeginArea(new Rect(20, 20, 280, 220), GUI.skin.box);
                GUILayout.Label("Kadenz — crew room (debug)");
                GUILayout.BeginHorizontal();
                GUILayout.Label("Address", GUILayout.Width(60));
                _address = GUILayout.TextField(_address);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("Port", GUILayout.Width(60));
                _port = GUILayout.TextField(_port);
                GUILayout.EndHorizontal();
                var port = ushort.TryParse(_port, out var p) ? p : ConnectionController.DefaultPort;
                if (GUILayout.Button("Host")) _connection.StartHost(port);
                if (GUILayout.Button("Join")) _connection.StartClient(_address, port);
                GUILayout.Label(_connection.LastMessage);
                GUILayout.EndArea();
                return;
            }

            GUILayout.BeginArea(new Rect(10, 10, 260, 60), GUI.skin.box);
            var role = nm.IsHost ? "Host" : nm.IsConnectedClient ? "Client" : "Connecting...";
            GUILayout.Label($"{role} (id {nm.LocalClientId})  players: {CrewPlayer.AllFor(nm).Count}");
            if (GUILayout.Button("Disconnect")) _connection.Disconnect();
            GUILayout.EndArea();
        }
    }
}
