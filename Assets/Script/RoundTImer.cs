using System.Collections.Generic;
using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RoundTImer : NetworkBehaviour
{
    [SerializeField] private string _resultSceneName;
    [SerializeField] private string _gameSceneName;
    [SerializeField] private TextMeshProUGUI _timerText;
    [SerializeField] private int _roundTimerSeconds;

    private NetworkVariable<int> _remainSeconds = new(0);
    private Coroutine _countdownRoutine;

    public override void OnNetworkSpawn()
    {
        BindValueEvents();
        InitServerTimer();
        InitDisplay();
    }

    public override void OnNetworkDespawn()
    {
        StopCountdown();
        UnbindValueEvents();
        UnbindSceneEvents();
    }

    private void BindValueEvents()
    {
        _remainSeconds.OnValueChanged += HandleRemainingSecondsChanged;
    }

    private void UnbindValueEvents()
    {
        _remainSeconds.OnValueChanged -= HandleRemainingSecondsChanged;
    }

    private void HandleRemainingSecondsChanged(int prevTime, int curTime)
    {
        ShowRemainSeconds(curTime);
    }

    private void ShowRemainSeconds(int seconds)
    {
        _timerText.text = $"Time: {seconds}s";
    }

    private void InitServerTimer()
    {
        if (!IsServer) return;
        
        _remainSeconds.Value = _roundTimerSeconds;
        // Scene Load 완료 이벤트 구독을 해주는 부분
        BindSceneEvents();
    }

    private void BindSceneEvents()
    {
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
    }

    private void UnbindSceneEvents()
    {
        if (!IsServer) return;

        // 셧다운의 경우 대비
        if (NetworkManager.SceneManager == null) return;
        
        NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
    }

    private void StartCountdown()
    {
        if (_countdownRoutine != null) return;
        _countdownRoutine = StartCoroutine(CountdownRoutine());
    }

    private void StopCountdown()
    {
        if (_countdownRoutine == null) return;
        StopCoroutine(_countdownRoutine);
        _countdownRoutine = null;
    }

    private void HandleLoadEventCompleted(string sceneName, LoadSceneMode mode,
                                          List<ulong> clientCompletedId,
                                          List<ulong> clientTimeoutId)
    {
        if (sceneName != _gameSceneName) return;
        // Countdown Coroutine 필요
        StartCountdown();
    }
    
    private void InitDisplay()
    {
        ShowRemainSeconds(_remainSeconds.Value);
    }

    private IEnumerator CountdownRoutine()
    {
        WaitForSeconds wait = new(1f);

        while (_remainSeconds.Value > 0f)
        {
            yield return wait;
            _remainSeconds.Value--;
        }

        _countdownRoutine = null;
        // 결과 Scene 반영
        LoadResultScene();   
    }

    private void LoadResultScene()
    {
        SceneEventProgressStatus status = NetworkManager.SceneManager.LoadScene(_resultSceneName, 
                                                                                LoadSceneMode.Single);
        if(status == SceneEventProgressStatus.Started) return;
        Debug.LogWarning($"RoundTimer: 결과 Scene 로드 실패 - {status}");
    }
}