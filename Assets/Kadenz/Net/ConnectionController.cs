using System;
using System.Collections;
using Kadenz.Hub;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kadenz.Net
{
    /// <summary>
    /// Starts and stops the session (direct IP via Unity Transport). On host start it spawns the
    /// persistent <see cref="CrewSession"/> and loads the crew room; when a client stops it
    /// goes back to the boot scene.
    /// Command line: <c>-kadenz-host</c>, <c>-kadenz-join &lt;address&gt;</c>, <c>-kadenz-port &lt;port&gt;</c>.
    /// </summary>
    public sealed class ConnectionController : MonoBehaviour
    {
        public const string DefaultAddress = "127.0.0.1";
        public const ushort DefaultPort = 7777;

        [SerializeField] private NetworkManager _networkManager;
        [SerializeField] private UnityTransport _transport;
        [SerializeField] private NetworkObject _sessionPrefab;
        [SerializeField] private HubTuning _tuning;

        private bool _quitAfterShutdown;

        public NetworkManager NetworkManager => _networkManager;
        public string LastMessage { get; private set; } = "";
        public bool IsRunning => _networkManager.IsListening;

        private void Awake()
        {
            // Two instances on one machine must both keep simulating.
            Application.runInBackground = true;
            _networkManager.NetworkConfig.ConnectionApproval = true;
            _networkManager.ConnectionApprovalCallback = ApproveConnection;
            _networkManager.OnServerStarted += OnServerStarted;
            _networkManager.OnClientStopped += OnClientStopped;
            _networkManager.OnClientDisconnectCallback += OnClientDisconnect;
            Application.wantsToQuit += OnWantsToQuit;
        }

        // NGO tears down abruptly on quit, so the host would only notice after the transport timeout.
        // Hold the quit back until a proper shutdown has told the other side.
        private bool OnWantsToQuit()
        {
            if (_quitAfterShutdown || !IsRunning) return true;
            _quitAfterShutdown = true;
            StartCoroutine(ShutdownThenQuit());
            return false;
        }

        private IEnumerator ShutdownThenQuit()
        {
            _networkManager.Shutdown();
            var waited = 0f;
            while (_networkManager.ShutdownInProgress && waited < 1f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
            Application.Quit();
        }

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            var port = DefaultPort;
            string join = null;
            var host = false;
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] == "-kadenz-host") host = true;
                else if (args[i] == "-kadenz-join" && i + 1 < args.Length) join = args[i + 1];
                else if (args[i] == "-kadenz-port" && i + 1 < args.Length && ushort.TryParse(args[i + 1], out var p)) port = p;
            }

            if (host) StartHost(port);
            else if (join != null) StartClient(join, port);
        }

        private void OnDestroy()
        {
            // Static event: must go even if the network manager was destroyed first.
            Application.wantsToQuit -= OnWantsToQuit;
            if (_networkManager == null) return;
            _networkManager.OnServerStarted -= OnServerStarted;
            _networkManager.OnClientStopped -= OnClientStopped;
            _networkManager.OnClientDisconnectCallback -= OnClientDisconnect;
        }

        public bool StartHost(ushort port)
        {
            if (IsRunning) return false;
            _transport.SetConnectionData(DefaultAddress, port, "0.0.0.0");
            var ok = _networkManager.StartHost();
            LastMessage = ok ? $"Hosting on port {port}" : "Could not start host (port in use?)";
            return ok;
        }

        public bool StartClient(string address, ushort port)
        {
            if (IsRunning) return false;
            _transport.SetConnectionData(address, port);
            var ok = _networkManager.StartClient();
            LastMessage = ok ? $"Connecting to {address}:{port}..." : "Could not start client";
            return ok;
        }

        public void Disconnect()
        {
            if (!IsRunning) return;
            LastMessage = "Disconnected";
            _networkManager.Shutdown();
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            var full = _networkManager.ConnectedClientsIds.Count >= _tuning.MaxPlayers;
            response.Approved = !full;
            response.Reason = full ? "The crew room is full." : string.Empty;
            response.CreatePlayerObject = !full;
        }

        private void OnServerStarted()
        {
            var session = Instantiate(_sessionPrefab);
            DontDestroyOnLoad(session.gameObject);
            session.Spawn(destroyWithScene: false);
            _networkManager.SceneManager.LoadScene(SceneNames.CrewRoom, LoadSceneMode.Single);
        }

        private void OnClientDisconnect(ulong clientId)
        {
            if (_networkManager.IsServer || clientId != _networkManager.LocalClientId) return;
            var reason = _networkManager.DisconnectReason;
            LastMessage = string.IsNullOrEmpty(reason) ? "Disconnected from host" : reason;
        }

        private void OnClientStopped(bool wasHost)
        {
            if (SceneManager.GetActiveScene().name != SceneNames.Boot) SceneManager.LoadScene(SceneNames.Boot);
        }
    }
}
