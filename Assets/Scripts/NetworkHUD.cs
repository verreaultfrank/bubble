using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

// Replacement for UNet's NetworkManagerHUD: Host / Client / Server buttons in the top-left corner.
public class NetworkHUD : MonoBehaviour
{
    public int offsetX = 10;
    public int offsetY = 10;

    private string address = "127.0.0.1";

    void OnGUI()
    {
        NetworkManager manager = NetworkManager.Singleton;
        if (manager == null)
            return;

        GUILayout.BeginArea(new Rect(offsetX, offsetY, 260, 200));

        if (!manager.IsClient && !manager.IsServer) {
            UnityTransport transport = manager.GetComponent<UnityTransport>();

            if (GUILayout.Button("Host (play + let others join)"))
                manager.StartHost();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Join as Client")) {
                transport.ConnectionData.Address = address;
                manager.StartClient();
            }
            address = GUILayout.TextField(address, GUILayout.Width(120));
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Server Only (no player)"))
                manager.StartServer();
        } else {
            string mode = manager.IsHost ? "Host" : manager.IsServer ? "Server" : "Join as Client";
            GUILayout.Label("Mode: " + mode);

            if (GUILayout.Button("Stop"))
                manager.Shutdown();
        }

        GUILayout.EndArea();
    }
}
