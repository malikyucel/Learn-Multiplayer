using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Learn.Shared
{
    // Lesson 1.1: Start Host / Server / Client and observe connection events.
    // Note: this is a plain MonoBehaviour, NOT a NetworkBehaviour. The code that
    // starts the network cannot itself be a network object.
    public class ConnectionPanel : MonoBehaviour
    {
        NetworkManager nm;
        float startTime; // used in the "break" step to measure how long a connect attempt waits

        void Start()
        {
            nm = NetworkManager.Singleton; // the single network manager in the scene

            // Safety check: does the NetworkManager know its transport?
            if (nm.NetworkConfig.NetworkTransport == null)
            {
                nm.NetworkConfig.NetworkTransport = nm.GetComponent<UnityTransport>();
                Debug.LogWarning("[Connection] Network Transport was empty, assigned UnityTransport. Also set it in the Inspector.");
            }

            // Subscribe to the important network moments
            nm.OnServerStarted += OnServerStarted;
            nm.OnClientConnectedCallback += OnClientConnected;
            nm.OnClientDisconnectCallback += OnClientDisconnected;
        }

        void OnDestroy()
        {
            // Unsubscribe (NetworkManager may outlive this component)
            if (nm == null) return;
            nm.OnServerStarted -= OnServerStarted;
            nm.OnClientConnectedCallback -= OnClientConnected;
            nm.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        // ---------- Events ----------

        void OnServerStarted()
        {
            Log("OnServerStarted: server is listening.");
        }

        void OnClientConnected(ulong clientId)
        {
            // On the server: fires for every client that connects.
            // On a client: fires only when this client itself connects.
            Log($"OnClientConnected: id={clientId}  (my id={nm.LocalClientId})");
        }

        void OnClientDisconnected(ulong clientId)
        {
            float elapsed = Time.realtimeSinceStartup - startTime;
            Log($"OnClientDisconnect: id={clientId}  elapsed={elapsed:F1}s  reason='{nm.DisconnectReason}'");
        }

        // ---------- UI (IMGUI: quick panel without building scene UI) ----------

        void OnGUI()
        {
            if (nm == null) return;
            GUILayout.BeginArea(new Rect(10, 10, 280, 400));

            bool networkOff = !nm.IsClient && !nm.IsServer;

            if (networkOff)
            {
                var transport = (UnityTransport)nm.NetworkConfig.NetworkTransport;
                GUILayout.Label($"Address: {transport.ConnectionData.Address}:{transport.ConnectionData.Port}");

                if (GUILayout.Button("Host"))   StartAs("StartHost",   nm.StartHost);
                if (GUILayout.Button("Server")) StartAs("StartServer", nm.StartServer);
                if (GUILayout.Button("Client")) StartAs("StartClient", nm.StartClient);
            }
            else
            {
                string role = nm.IsHost ? "Host" : nm.IsServer ? "Server" : "Client";
                GUILayout.Label($"Role: {role}");
                GUILayout.Label($"LocalClientId: {nm.LocalClientId}");

                // The client may still be knocking on the door
                if (nm.IsClient && !nm.IsConnectedClient)
                    GUILayout.Label($"Connecting... {Time.realtimeSinceStartup - startTime:F1}s");

                // Only the server knows the list of connected clients
                if (nm.IsServer)
                    GUILayout.Label($"Connected clients: {nm.ConnectedClientsIds.Count}");

                if (GUILayout.Button("Shutdown"))
                {
                    nm.Shutdown();
                    Log("Shutdown called.");
                }
            }

            GUILayout.EndArea();
        }

        void StartAs(string methodName, System.Func<bool> startMethod)
        {
            startTime = Time.realtimeSinceStartup;
            bool result = startMethod();
            // Careful: true = "the attempt has started", NOT "connected"
            Log($"{methodName}() returned: {result}");
        }

        static void Log(string message) => Debug.Log($"[Connection {Time.realtimeSinceStartup:F1}s] {message}");
    }
}
