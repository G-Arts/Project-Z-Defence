using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class NetworkDebugUI : MonoBehaviour
{
    [Header("Test Ayarları")]
    [SerializeField] private string ipAddress = "127.0.0.1";
    [SerializeField] private bool showDebugPanel = true;

    private void Update()
    {
        if (Keyboard.current == null || NetworkConnectionManager.Instance == null) return;

        // Fare imleci kilitliyken bile hızlıca test edebilmek için kısayollar
        if (Keyboard.current.f5Key.wasPressedThisFrame)
        {
            NetworkConnectionManager.Instance.StartHost();
        }
        else if (Keyboard.current.f6Key.wasPressedThisFrame)
        {
            NetworkConnectionManager.Instance.StartClient(ipAddress);
        }
        else if (Keyboard.current.f7Key.wasPressedThisFrame)
        {
            NetworkConnectionManager.Instance.Disconnect();
        }
        else if (Keyboard.current.f8Key.wasPressedThisFrame)
        {
            showDebugPanel = !showDebugPanel;
        }
    }

    private void OnGUI()
    {
        if (!showDebugPanel || NetworkManager.Singleton == null || NetworkConnectionManager.Instance == null)
            return;

        // Sağ üstte Gold metninin hemen altında, Center Health ile çakışmayan konum
        float width = 260f;
        float height = 210f;
        float x = Mathf.Max(15f, Screen.width - width - 15f);
        float y = 75f;

        GUILayout.BeginArea(new Rect(x, y, width, height), "Multiplayer Test (F5/F6/F7 | F8: Gizle)", GUI.skin.window);

        if (!NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsServer)
        {
            GUILayout.Label("Hedef IP:");
            ipAddress = GUILayout.TextField(ipAddress);

            if (GUILayout.Button("Host Başlat (F5)"))
            {
                NetworkConnectionManager.Instance.StartHost();
            }

            if (GUILayout.Button("Client Bağlan (F6)"))
            {
                NetworkConnectionManager.Instance.StartClient(ipAddress);
            }
        }
        else
        {
            string mode = NetworkManager.Singleton.IsHost ? "Host" : (NetworkManager.Singleton.IsServer ? "Server" : "Client");
            int playerCount = NetworkManager.Singleton.ConnectedClientsIds.Count;
            int maxPlayers = NetworkConnectionManager.Instance.MaxPlayers;

            GUILayout.Label($"Mod: {mode} | Tab: İmleç");
            GUILayout.Label($"Client ID: {NetworkManager.Singleton.LocalClientId}");
            if (NetworkManager.Singleton.IsServer)
            {
                GUILayout.Label($"Bağlı Oyuncu: {playerCount} / {maxPlayers}");

                if (GameManager.Instance != null)
                {
                    bool ff = GameManager.Instance.IsFriendlyFireEnabled;
                    if (GUILayout.Button($"Friendly Fire: {(ff ? "AÇIK" : "KAPALI")}"))
                    {
                        GameManager.Instance.SetFriendlyFire(!ff);
                    }
                }
            }

            if (GUILayout.Button("Bağlantıyı Kes (F7)"))
            {
                NetworkConnectionManager.Instance.Disconnect();
            }
        }

        GUILayout.EndArea();
    }
}