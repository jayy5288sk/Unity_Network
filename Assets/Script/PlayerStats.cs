using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class PlayerStats : NetworkBehaviour
{
    [SerializeField] private int _defaultHealth;
    [SerializeField] private TextMeshProUGUI _scoreText;
    [SerializeField] private TextMeshProUGUI _healthText;
    
    private NetworkVariable<int> _score = new(0);
    private NetworkVariable<int> _health = new();
    
    public int Score => _score.Value;
    public int Health => _health.Value;

    public event Action OnDied;
    
    public override void OnNetworkSpawn()
    {
        InitStats();
        // value 변화에 대한 기능 바인딩
        BindScoreChanged();
        // 초기화
        InitDisplay();
    }

    private void InitStats()
    {
        ResetHealth();
    }

    public void ResetHealth()
    {
        _health.Value = _defaultHealth;
        ShowHealth(_health.Value);
    }

    public override void OnNetworkDespawn()
    {
        // 언바인딩
        UnbindScoreChanged();
    }

    public void TakeDamage(int damage)
    {
        if (!IsServer) return;
        _health.Value = Mathf.Clamp(_health.Value - damage, 0, _defaultHealth);
        ShowHealth(_health.Value);
        
        if (_health.Value > 0) return;
        OnDied?.Invoke();

        //Debug.Log($"{OwnerClientId}: TakeDamage {damage}");
    }

    public void AddScore(int amount)
    {
        if (!IsServer) return;
        _score.Value += amount;
    }

    private void BindScoreChanged()
    {
        _score.OnValueChanged += HandleScoreChanged;
    }

    private void UnbindScoreChanged()
    {
        _score.OnValueChanged -= HandleScoreChanged;
    }

    private void HandleScoreChanged(int previous, int current)
    {
        ShowScore(current);
    }

    private void InitDisplay()
    {
        ShowScore(Score);
        ShowHealth(Health);
    }
    
    private void ShowScore(int score)
    {
        _scoreText.text = $"{score}";
    }
    
    private void ShowHealth(int health)
    {
        _healthText.text = $"{health}";
    }
}