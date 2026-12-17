using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveRef;
    [SerializeField] private float _moveSpeed;
    [SerializeField] private Color _teamColor;
    [SerializeField] private Renderer _renderer;
    
    private Vector2 _moveInput;

    public override void OnNetworkSpawn() => InitOwnerPlayer();
    public override void OnNetworkDespawn() => ReleaseOwnerPlayer();

    private void Update()
    {
        Move();
    }
    
    private void InitOwnerPlayer()
    {
        // 플레이어라면
        if(!IsOwner) return;
        // 색상 변경
        ApplyOwnerColor();
        // InputEvent 활성화 및 Binding
        OnInputActions();
        BindInputActions();
    }

    private void ReleaseOwnerPlayer()
    {
        if(!IsOwner) return;
        // InputEvent 비활성화 및 Unbind
        UnbindInputActions();
        OffInputActions();
    }

    private void OnInputActions()
    {
        _moveRef.action.Enable();
    }

    private void OffInputActions()
    {
        _moveRef.action.Disable();
    }

    private void BindInputActions()
    {
        _moveRef.action.performed += HandleMoveInput;
        _moveRef.action.canceled += HandleMoveInput;
    }

    private void UnbindInputActions()
    {
        _moveRef.action.performed -= HandleMoveInput;
        _moveRef.action.canceled -= HandleMoveInput;
    }

    private void Move()
    {
        if(!IsOwner) return;
        Vector3 direction = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
        transform.position += direction * (_moveSpeed * Time.deltaTime);
    }
    
    private void HandleMoveInput(InputAction.CallbackContext context)
    {
        _moveInput = context.ReadValue<Vector2>();
    }
    
    private void ApplyOwnerColor()
    {
        _renderer.material.color = _teamColor;
    }
}