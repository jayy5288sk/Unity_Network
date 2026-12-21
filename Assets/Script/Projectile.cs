using System.Collections;
using UnityEngine;
using Unity.Netcode;
using Unity.VisualScripting;

public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed;
    [SerializeField] private float _lifeTime;
    [SerializeField] private int _damage;
    
    private ulong _shooterClientId;

    private void OnTriggerEnter(Collider other) => TryHit(other);

    public override void OnNetworkSpawn() => StartLifetime();

    public void Update() => MoveForward();

    public void Init(ulong shooterId)
    {
        _shooterClientId = shooterId;
    }

    private void TryHit(Collider collider)
    {
        if (!IsServer || !IsSpawned) return;

        if (collider.isTrigger) return; // 상호 트리거여도 return 처리
        
        if (collider.TryGetComponent(out PlayerStats stats))
        {
            if(stats.OwnerClientId == _shooterClientId) return; // 자기 자신일 경우
            stats.TakeDamage(_damage);
            Debug.Log($"{_shooterClientId}가 꽁껶 → To: {stats.OwnerClientId}");
            // TODO: 효과 출력
            collider.GetComponent<PlayerHitEffect>().PlayEffectRPC();
        }
        
        NetworkObject.Despawn();
    }

    private void MoveForward()
    {
        if (!IsServer) return;
        
        transform.position += transform.forward * (_speed * Time.deltaTime);
    }

    private void StartLifetime()
    {
        if (!IsServer) return;
        
        // Coroutine으로 일정 시간 이후 파괴
        StartCoroutine(DespawnAfterLifetime());
    }
    
    private IEnumerator DespawnAfterLifetime()
    {
        yield return new WaitForSeconds(_lifeTime);

        if (!IsSpawned) yield break; // 만들어졌다와 스폰되었다는 엄밀히 다르다.
        
        NetworkObject.Despawn();
    }
}