using UnityEngine;
using Unity.Netcode;
using UnityEngine.InputSystem;

public class PlayerAttack : NetworkBehaviour
{
    [SerializeField] private float _fireCooldown;
    [SerializeField] private InputActionReference _fireInput;
    [SerializeField] private NetworkObject _projectilePrefab;
    [SerializeField] private Transform _muzzlePoint;
    
    private float _nextFireCooltime;
    
    public override void OnNetworkSpawn() => InitOwnerAttack();

    public override void OnNetworkDespawn() => ReleaseOwnerAttack();

    private void InitOwnerAttack()
    {
        if(!IsOwner) return;
        ActiveInputActions();
        BindInputEvents();
    }

    private void ReleaseOwnerAttack()
    {
        if (!IsOwner) return;
        DeactiveInputActions();
        UnbindInputEvents();
    }

    private void ActiveInputActions()
    {
        _fireInput.action.Enable();
    }

    private void DeactiveInputActions()
    {
        _fireInput.action.Disable();
    }

    private void BindInputEvents()
    {
        // 공격 키가 눌렸을 때 기능 바인딩
        _fireInput.action.performed += HandleAttack;
    }

    private void UnbindInputEvents()
    {
        // 언바인딩
        _fireInput.action.performed -= HandleAttack;
    }
    
    // 서버만 발사체를 생성할 수 있다.
    //      → 키 입력에 대한 반응이되 로직은 서버에서 처리
    private void HandleAttack(InputAction.CallbackContext context)
    {
        FireRPC(_muzzlePoint.forward);
    }
    
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void FireRPC(Vector3 direction)
    {
        // 연사 제한 걸리면 발사 X
        if (!TryUseCooldown()) return;
        
        SpawnProjectile(direction);
    }

    private void SpawnProjectile(Vector3 direction)
    {
        //NetworkObject proj = Instantiate(_projectilePrefab, direction, Quaternion.identity);
        //proj.Spawn();
        
        NetworkObject proj = _projectilePrefab.InstantiateAndSpawn
                             (
                             NetworkManager,
                             NetworkManager.ServerClientId,
                             false, false, false,
                             _muzzlePoint.transform.position,
                             Quaternion.LookRotation(direction)
                             );
        
        // proj.GetComponent<Projectile>().초기화, 이동, ...
        proj.GetComponent<Projectile>().Init(OwnerClientId);
    }

    private bool TryUseCooldown()
    {
        if(Time.time < _nextFireCooltime) return false;
        
        _nextFireCooltime = Time.time + _fireCooldown;
        return true;
    }
}