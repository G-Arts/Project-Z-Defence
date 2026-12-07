using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

public class NetworkConnectionManager : MonoBehaviour
{
    public static NetworkConnectionManager Instance { get; private set; }

    [Header("Bağlantı Ayarları")]
    [SerializeField] private int maxPlayers = 4;
    [SerializeField] private string defaultAddress = "127.0.0.1";
    [SerializeField] private ushort defaultPort = 7777;

    [Header("Spawn Noktaları & Bekleme Kamerası")]
    [SerializeField] private Vector3[] spawnPositions = new Vector3[]
    {
        new Vector3(-5f, 2f, -5f),
        new Vector3(5f, 2f, -5f),
        new Vector3(-5f, 2f, 5f),
        new Vector3(5f, 2f, 5f)
    };
    [SerializeField] private GameObject lobbyCamera;

    public int MaxPlayers => maxPlayers;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("[Network] Sahnede NetworkManager bulunamadı!");
            return;
        }

        if (lobbyCamera == null)
        {
            lobbyCamera = GameObject.Find("LobbyCamera");
        }

        NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
        NetworkManager.Singleton.ConnectionApprovalCallback = ApprovalCheck;
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.ConnectionApprovalCallback = null;
            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
        }
    }

    private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        int currentCount = NetworkManager.Singleton.ConnectedClientsIds.Count;
        if (currentCount >= maxPlayers)
        {
            response.Approved = false;
            response.Reason = $"Sunucu dolu! Maksimum {maxPlayers} oyuncu katılabilir.";
            Debug.LogWarning($"[Network] Bağlantı reddedildi (ClientId: {request.ClientNetworkId}): Sunucu dolu ({currentCount}/{maxPlayers}).");
            return;
        }

        response.Approved = true;
        response.CreatePlayerObject = NetworkManager.Singleton.NetworkConfig.PlayerPrefab != null;
        response.Position = GetSpawnPosition(request.ClientNetworkId);
        response.Rotation = Quaternion.identity;
    }

    public Vector3 GetSpawnPosition(ulong clientId)
    {
        if (spawnPositions == null || spawnPositions.Length == 0)
            return new Vector3(0f, 2f, 0f);

        int index = (int)(clientId % (ulong)spawnPositions.Length);
        return spawnPositions[index];
    }

    public void SetLobbyCameraActive(bool isActive)
    {
        if (lobbyCamera == null)
        {
            lobbyCamera = GameObject.Find("LobbyCamera");
        }

        if (lobbyCamera != null)
        {
            lobbyCamera.SetActive(isActive);
        }
    }

    public void StartHost()
    {
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.IsListening) return;

        ConfigureTransport(defaultAddress, defaultPort);
        bool started = NetworkManager.Singleton.StartHost();
        Debug.Log(started
            ? $"<color=green>[Network]</color> Host başlatıldı ({defaultAddress}:{defaultPort})."
            : "<color=red>[Network]</color> Host başlatılamadı!");
    }

    public void StartClient(string ipAddress = null)
    {
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.IsListening) return;

        string targetIp = string.IsNullOrWhiteSpace(ipAddress) ? defaultAddress : ipAddress.Trim();
        ConfigureTransport(targetIp, defaultPort);
        bool started = NetworkManager.Singleton.StartClient();
        Debug.Log(started
            ? $"<color=cyan>[Network]</color> Sunucuya bağlanılıyor ({targetIp}:{defaultPort})..."
            : "<color=red>[Network]</color> Client başlatılamadı!");
    }

    public void Disconnect()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) return;

        NetworkManager.Singleton.Shutdown();
        SetLobbyCameraActive(true);
        Debug.Log("<color=yellow>[Network]</color> Bağlantı sonlandırıldı.");
    }

    private void ConfigureTransport(string address, ushort port)
    {
        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport != null)
        {
            transport.SetConnectionData(address, port);
        }
    }

    private void HandleClientConnected(ulong clientId)
    {
        int count = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsIds.Count : 0;
        Debug.Log($"<color=green>[Network]</color> Oyuncu bağlandı. ClientId: {clientId} | Toplam: {count}/{maxPlayers}");
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        string reason = NetworkManager.Singleton != null ? NetworkManager.Singleton.DisconnectReason : "";
        Debug.Log($"<color=yellow>[Network]</color> Oyuncu ayrıldı. ClientId: {clientId} | Sebep: {(string.IsNullOrEmpty(reason) ? "Normal çıkış" : reason)}");

        if (NetworkManager.Singleton != null && clientId == NetworkManager.Singleton.LocalClientId)
        {
            SetLobbyCameraActive(true);
        }
    }
}