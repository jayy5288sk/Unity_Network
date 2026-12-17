using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class Coin : NetworkBehaviour
{
    [SerializeField] private float _lifeTime;

    public override void OnNetworkSpawn() => StartLifeTime();

    private void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    private void TryCollect(Collider other)
    {
        if (!IsServer || !IsSpawned) return;
        if (!other.TryGetComponent(out PlayerStats stat)) return;
        
        stat.AddScore(1);
        Debug.Log($"점수 추가됨: {stat.Score}");
        NetworkObject.Despawn();
    }
    
    private void StartLifeTime()
    {
        if(!IsServer) return;
        StartCoroutine(DespawnAfterLifetime());
    }
    
    private IEnumerator DespawnAfterLifetime()
    {
        yield return new WaitForSeconds(_lifeTime);
        NetworkObject.Despawn();
    }
    
    /*// 기존 싱글 게임 : Monobehaviour
    private void Start()
    {
        StartCoroutine(DespawnAfterLifeTime());
    }

    private IEnumerator DespawnAfterLifeTime()
    {
        yield return new WaitForSeconds(_lifeTime);
        Destroy(gameObject);
    }*/
}
