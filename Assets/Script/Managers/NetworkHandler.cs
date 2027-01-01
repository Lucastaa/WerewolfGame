using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkHandler : MonoBehaviour, INetworkRunnerCallbacks
{
    private NetworkRunner _runner;
    public GameObject playerPrefab;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    void Start() { }

    public async void StartGameAndLoadScene()
    {
        // 1. Kiểm tra lại biến _runner một lần nữa
        if (_runner == null)
        {
            _runner = GetComponent<NetworkRunner>();
        }

        // 2. Nếu vẫn null (do trên GameObject chưa có component này), hãy tạo mới nó
        if (_runner == null)
        {
            _runner = gameObject.AddComponent<NetworkRunner>();
        }

        // 3. Bây giờ mới an tâm gán ProvideInput
        _runner.ProvideInput = true;

        // 2. Xác định Scene đích (LobbyScene)
        // Cách an toàn: Bạn nên xem trong Build Settings xem LobbyScene là số mấy (ví dụ số 1)
        // Hoặc dùng: SceneRef.FromIndex(SceneManager.GetSceneByName("LobbyScene").buildIndex)
        var lobbySceneRef = SceneRef.FromIndex(3); // Thay số 1 bằng số thứ tự thật trong Build Settings

        // 3. Bắt đầu kết nối và yêu cầu Fusion đổi Scene
        await _runner.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            SessionName = "WerewolfRoom_01", 
            Scene = lobbySceneRef, 
            SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
        });

        Debug.Log("Đang kết nối và chuyển sang Lobby...");
    }
    
    private Vector3 GetCustomSpawnPosition(int playerIndex)
    {
        // playerIndex sẽ chạy từ 0, 1, 2, 3...
        float x = 0;
        float y = 3.6f; // Hàng đầu tiên

        // Hàng 1 (y = 3.6)
        if (playerIndex == 0) x = -1.45f;
        else if (playerIndex == 1) x = 0f;
        else if (playerIndex == 2) x = 1.45f;
    
        // Hàng 2 (y = 2.2)
        else if (playerIndex == 3) 
        {
            x = -1.45f; // Bắt đầu lại từ bên trái
            y = 2.2f;
        }
        // Bạn có thể viết tiếp cho người chơi 5, 6... bằng logic tương tự
        else 
        {
            x = (playerIndex % 3 - 1) * 1.45f;
            y = 3.6f - (playerIndex / 3) * 1.4f; // Khoảng cách y là 3.6 - 2.2 = 1.4
        }

        return new Vector3(x, y, 0);
    }
    
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    
    public void OnSceneLoadDone(NetworkRunner runner) 
    { 
        if (SceneManager.GetActiveScene().buildIndex == 3)
        {
            if (runner.LocalPlayer != null)
            {
                // Lấy số thứ tự người chơi hiện tại trong phòng (0, 1, 2...)
                // Lưu ý: Trong Shared Mode, ActivePlayers.Count giúp xác định vị trí
                int playerNumber = runner.ActivePlayers.Count() - 1; 
                if (playerNumber < 0) playerNumber = 0;

                Vector3 spawnPos = GetCustomSpawnPosition(playerNumber);

                Debug.Log($"Spawn người chơi thứ {playerNumber + 1} tại {spawnPos}");
            
                runner.Spawn(playerPrefab, spawnPos, Quaternion.identity, runner.LocalPlayer);
            }
        }
    }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
}