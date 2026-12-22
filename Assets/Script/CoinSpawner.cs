using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class CoinSpawner : NetworkBehaviour
{
    [SerializeField] private float _spawnAreaSize;
    [SerializeField] private Vector3 _gizmoOffset;
    [SerializeField] private NetworkObject _coinPrefab;
    [SerializeField] private float _spawnInterval;
    
    private Coroutine _spawnCoroutine;

    public override void OnNetworkSpawn() => StartSpawning();
    public override void OnNetworkDespawn() => StopSpawning();

    /*private void Start() => BindNetworkEvents();
    private void OnDestroy() => UnbindNetworkEvents();
    private void BindNetworkEvents()
    {
        NetworkManager.Singleton.OnServerStarted += HandleServerStarted;
        NetworkManager.Singleton.OnServerStopped += HandleServerStopped;
    }

    private void UnbindNetworkEvents()
    {
        if(NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnServerStarted -= HandleServerStarted;
        NetworkManager.Singleton.OnServerStopped -= HandleServerStopped;
    }*/
    
    private void StartSpawning()
    {
        if (!IsServer) return;
        
        // 코루틴 시작, SpawnInterval 마다 Spawn
        if(_spawnCoroutine != null) return;
        _spawnCoroutine = StartCoroutine(SpawnCoroutine());
    }

    private void StopSpawning()
    {
        if (!IsServer) return;
        
        // 코루틴 정지
        if(_spawnCoroutine == null) return;
        StopCoroutine(_spawnCoroutine);
        _spawnCoroutine = null;
    }

    private IEnumerator SpawnCoroutine()
    {
        WaitForSeconds wait = new WaitForSeconds(_spawnInterval);
        while (true)
        {
            yield return wait;
            Spawn();
        }
    }

    private void Spawn()
    {
        float half = _spawnAreaSize / 2;
        float x = Random.Range(-half, half);
        float z = Random.Range(-half, half);
        Vector3 position = new Vector3(x, 0, z);
        
        /*NetworkObject coin = Instantiate(_coinPrefab, position, Quaternion.identity);
        coin.Spawn();*/

        _coinPrefab.InstantiateAndSpawn(
                    NetworkManager.Singleton,
                    NetworkManager.ServerClientId,
                    true, false, false,
                    position,
                    Quaternion.identity
                    );
    }
    
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.crimson;
        Vector3 center = transform.position + _gizmoOffset;
        Gizmos.DrawWireCube(center, new Vector3(_spawnAreaSize, 0.1f, _spawnAreaSize));
    }
}