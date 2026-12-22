using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class PlayerRespawn : NetworkBehaviour
{
    private PlayerStats _stats;
    private NetworkTransform _networkTransform;
    private Vector3 _spawnPosition;

    private void Awake() => CacheComponents();

    public override void OnNetworkSpawn() => BindStatsEvents();

    public override void OnNetworkDespawn() => UnbindStatsEvents();

    public void SetSpawnPosition(Vector3 spawnPosition)
    {
        _spawnPosition = spawnPosition;
    }
    
    private void BindStatsEvents()
    {
        if (!IsServer) return;
        _stats.OnDied += HandleDied;
    }

    private void UnbindStatsEvents()
    {
        if (!IsServer) return;
        _stats.OnDied -= HandleDied;
    }

    private void HandleDied()
    {
        Respawn();
    }

    private void Respawn()
    {
        _stats.ResetHealth();
        // 스폰 지점 옮기기
        TeleportRPC(_spawnPosition);
    }
    
    // RPC로 Owner 쪽에서 _spawnPosition으로 옮긴다.
    [Rpc(SendTo.Owner)]
    private void TeleportRPC(Vector3 position)
    {
        _networkTransform.Teleport(_spawnPosition, 
                                   Quaternion.identity, 
                                   transform.localScale);
    }
    
    private void CacheComponents()
    {
        _stats = GetComponent<PlayerStats>();
        _networkTransform = GetComponent<NetworkTransform>();
    }
}