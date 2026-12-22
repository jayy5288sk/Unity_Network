using System.Collections.Generic;
using Unity.Netcode;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerSpawner : NetworkBehaviour
{
    [SerializeField] private string _gameSceneName;
    [SerializeField] private NetworkObject _playerPrefab;
    [SerializeField] private Transform[] _spawnPoints;

    private Dictionary<ulong, int> _slotByClient = new(); // 몇 번 Id인지 확인
    private Dictionary<ulong, NetworkObject> _spawnPlayer = new(); // 중도에 나간 플레이어 처리용

    public override void OnNetworkSpawn() => BindNetworkEvents();

    public override void OnNetworkDespawn() => UnbindNetworkEvents();
    
    private void BindNetworkEvents()
    {
        if (!IsServer) return;
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
        NetworkManager.OnConnectionEvent += HandleConnectEvent;
    }

    private void UnbindNetworkEvents()
    {
        if (!IsServer) return;
        NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
        NetworkManager.OnConnectionEvent -= HandleConnectEvent;
    }
    
    // 이 기능은 Scene을 불러오기 완료 되었을 때를 산정한다
    private void HandleLoadEventCompleted(string sceneName, LoadSceneMode mode,
                                          List<ulong> clientCompleted,
                                          List<ulong> clientTimeOut)
    {
        if (sceneName != _gameSceneName) return;

        foreach (ulong clientId in clientCompleted)
        {
            SpawnPlayer(clientId);
        }
    }

    private void HandleConnectEvent(NetworkManager manager, ConnectionEventData data)
    {
        if (data.EventType == ConnectionEvent.ClientConnected)
        {
            SpawnPlayer(data.ClientId);
        }
        
        else if (data.EventType == ConnectionEvent.ClientDisconnected)
        {
            ReleaseSlot(data.ClientId);
        }
    }
    
    // Cliend ID Player Spawn (플레이어 스폰)
    private void SpawnPlayer(ulong clientId)
    {
        if (_slotByClient.ContainsKey(clientId)) return;

        int slot = FindEmptySlot();
        if (slot == -1)
        {
            Debug.LogWarning($"PlayerSpawner: 빈 스폰지점 없음 → {clientId}");
            return;
        }
        
        _slotByClient.Add(clientId, slot);
        Transform spawnPoint = _spawnPoints[slot];
        NetworkObject player = Instantiate(_playerPrefab, spawnPoint.position, 
                                           spawnPoint.rotation);
        player.SpawnAsPlayerObject(clientId, false);
        
        player.GetComponent<PlayerRespawn>().SetSpawnPosition(spawnPoint.position);
    }
    
    // Empty Slot Find Function (빈 슬롯 찾는 기능)
    private int FindEmptySlot()
    {
        for (int i = 0; i < _spawnPoints.Length; i++)
        {
            // 찾으면 return
            if(!_slotByClient.ContainsValue(i)) return i;
        }

        return -1;
    }
    
    // Return To Empty Slots Function (슬롯을 빈 공간으로 두는 기능) 
    private void ReleaseSlot(ulong clientId)
    {
        _slotByClient.Remove(clientId);
    }
}