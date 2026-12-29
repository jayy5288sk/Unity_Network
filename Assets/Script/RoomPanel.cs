using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Matchmaker.Models;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Firebase.Auth;

public class RoomPanel : MonoBehaviour
{
    [SerializeField] private string _nameKey = "name";
    [SerializeField] private string _readyKey = "Ready";
    [SerializeField] private string _readyTrue = "True";
    [SerializeField] private string _readyFalse = "False";
    
    [Header("방 생성 시 필요 정보")]
    [SerializeField] private int _minPlayerCount;
    [SerializeField] private int _idLength;
    [Header("방 구조 UI 정보")]
    [SerializeField] private GameObject _roomPanel;
    [SerializeField] private GameStarter _gameStarter;
    [SerializeField] private TextMeshProUGUI _roomNameText;
    [SerializeField] private TextMeshProUGUI _roomCodeText;
    [SerializeField] private Button _roomLeftButton;
    [SerializeField] private Button _startButton;
    [Header("플레이어 리스트")]
    [SerializeField] private GameObject[] _playerRows;
    [SerializeField] private TextMeshProUGUI[] _playerIdText;
    [SerializeField] private Button[] _readyButtons;
    [SerializeField] private TextMeshProUGUI[] _readyTexts;
    
    private ISession _session; // 이것을 주입하면서 켜줄 것이다.
    // 룸이 열리는 순간 활성화할 것.
    private bool _isSaving;
    private bool _isStarting;
    //private string MyName => FirebaseAuth.DefaultInstance.CurrentUser.DisplayName;
    public event Action OnLeft;

    private void OnEnable() => BindButtonEvents();
    private void OnDisable() => UnbindButtonEvents();
    private void OnDestroy() => UnbindSessionEvents();
    
    public void Open(ISession session)
    {
        _session = session;
        _isSaving = false;
        _isStarting = false;
        _roomPanel.SetActive(true);
        BindSessionEvents();
        ShowRoom();
        
        SaveMyName(); // Firebase로부터 불러온 닉네임
    }

    private void BindButtonEvents()
    {
        _startButton.onClick.AddListener(OnStartButtonClicked);
        _roomLeftButton.onClick.AddListener(OnLeaveButtonClicked);
        foreach (Button button in _readyButtons)
        {
            button.onClick.AddListener(OnReadyButtonClicked);
        }
    }

    private void UnbindButtonEvents()
    {
        _startButton.onClick.RemoveListener(OnStartButtonClicked);
        _roomLeftButton.onClick.RemoveListener(OnLeaveButtonClicked);
        foreach (Button button in _readyButtons)
        {
            button.onClick.RemoveListener(OnReadyButtonClicked);
        }
    }

    private void BindSessionEvents()
    {
        _session.Changed += HandleSessionChanged;
    }

    private void UnbindSessionEvents()
    {
        if (_session == null) return;
        _session.Changed -= HandleSessionChanged;
    }

    private async void OnLeaveButtonClicked()
    {
        // 호스트일 경우 다른 버튼이 동작하지 않아야 한다.
        // 하지만 안 잠굴 것이다. 이것은 별도로 해볼 것.
        try
        {
            // 나가기 요청 (기다림)
            // 클라이언트일 때와 호스트일 때 차이가 존재
            await LeaveSessionAsync();
            Debug.Log("RoomPanel: 방에서 나갔다");
            CloseRoom();
        }
        catch (SessionException e)
        {
            Debug.LogWarning($"RoomPanel: 방 나가기 실패 - {e.Error}/{e.Message}");
        }
    }

    private async Task LeaveSessionAsync()
    {
        if (_session.IsHost)
        {
            await _session.AsHost().DeleteAsync();
            return;
        }
        
        await _session.LeaveAsync(); // 클라이언트는 이렇게
    }
    
    private void HandleSessionChanged()
    {
        if (_session.State != SessionState.Connected)
        {
            CloseRoom();
            return;
        }
        
        ShowRoom();
    }

    private async void OnReadyButtonClicked()
    {
        _isSaving = true;
        ShowRoom();
        
        try
        {
            // PlayerProperty 사용(완료 때까지 기다림.)
            string value = IsReady(_session.CurrentPlayer) ? _readyFalse : _readyTrue;
            
            // 방 밖의 것은 public, 방 안은 private, 멤버들끼리는 Member.
            PlayerProperty property = new(value, VisibilityPropertyOptions.Member);
            _session.CurrentPlayer.SetProperty(_readyKey, property); //Dictionary처럼 씀.

            await _session.SaveCurrentPlayerDataAsync(); // 로컬 단에 있던 것을 올려줌.
            // Ready 상태 전달
            
        }
        catch (SessionException e)
        {
            // 실패 로그
            Debug.LogError($"RoomPanel: 준비 상태 저장 실패 - {e.Error}/{e.Message}");
        }
        
        _isSaving = false;
        
        if (_session != null)
        {
            ShowRoom();
        }
    }

    private async void OnStartButtonClicked()
    {
        if (!CanStartGame()) return;
        // if(게임을 시작할 수 있는 상태가 아니라면) return;
        _isStarting = true;
        
        try
        {
            await LockSessionAsync();
            // 세션 잠금(완료 때까지 기다림)
            _gameStarter.GameStart();
        }
        catch (SessionException e)
        {
            // 실패 로그
            Debug.LogError($"RoomPanel: 방 잠금 실패{e.Error}/{e.Message}");
            _isStarting = false;
            if(_session != null) ShowRoom();
        }
    }

    private void ShowRoom()
    {
        _roomNameText.text = _session.Name;
        _roomCodeText.text = _session.Code;
        // Player 리스트 최신화
        ShowPlayers();
        // Button 상태 최신화
        ShowStartButton();
    }

    private async Task LockSessionAsync()
    {
        IHostSession host = _session.AsHost();
        host.IsLocked = true;
        await host.SavePropertiesAsync();
        Debug.Log("RoomPanel: 방 잠금");
    }

    private async Task UnlockSessionAsync()
    {
        if (_session == null || !_session.IsHost || !_session.IsLocked) return;
        
        IHostSession host = _session.AsHost();
        host.IsLocked = false;
        await host.SavePropertiesAsync();
        Debug.Log("RoomPanel: 방 열림");
    }

    private void ShowPlayers()
    {
        IReadOnlyList<IReadOnlyPlayer> players = _session.Players;

        for (int i = 0; i < _playerRows.Length; i++)
        {
            bool hasPlayer = i < players.Count;
            _playerRows[i].SetActive(hasPlayer);
            if (!hasPlayer) continue;
            
            SetPlayerRows(i, players[i]);
        }
    }

    private void ShowStartButton()
    {
        _startButton.gameObject.SetActive(_session.IsHost);
        _startButton.interactable = CanStartGame();
    }

    private void CloseRoom()
    {
        if (_session == null) return;
        
        UnbindSessionEvents();
        _session = null;
        _roomPanel.SetActive(false);
        OnLeft?.Invoke();
    }
    
    // 한 칸의 상태를 바꿔주는 함수.
    private void SetPlayerRows(int index, IReadOnlyPlayer player)
    {
        string host = player.Id == _session.Host ? "(Host)" : ""; // 여기에 왕관 표시 O
        // Substring은 특정 길이만큼 잘라준다.
        //_playerIdText[index].text = $"{player.Id.Substring(0, _idLength)}{host}";
        //_playerIdText[index].text = $"{MyName}{host}";
        _playerIdText[index].text = $"{ResolvePlayerName(player)}{host}";
        // 레디 상태인가에 따라 다른 텍스트 표기
        _readyTexts[index].text = IsReady(player) ? "Ready" : "Not Ready"; 
        
        // 플레이어 속성을 바꾸는 것은 본인만 할 수 있다.
        bool isMine = player.Id == _session.CurrentPlayer.Id;
        _readyButtons[index].interactable = isMine && !_isSaving && !_isStarting;
    }
    
    // Ready에서의 string을 바꾸는 단
    private bool IsReady(IReadOnlyPlayer player)
    {
        //PlayerProperty property = player.Properties[_readyKey];
        if (!player.Properties.TryGetValue(_readyKey, out PlayerProperty property))
        {
            return false;
        }
        
        return property.Value == _readyTrue;
    }

    private bool CanStartGame()
    {
        // 호스트여야 하고 시작 상태가 아닐 것.
        if (!_session.IsHost || _isStarting || _isSaving) return false;
        return IsAllPlayersReady();
    }

    private bool IsAllPlayersReady()
    {
        IReadOnlyList<IReadOnlyPlayer> players = _session.Players;

        if (players.Count < _minPlayerCount) return false;

        foreach (IReadOnlyPlayer player in players)
        {
            if (!IsReady(player)) return false;
        }

        return true;
    }

    private async void SaveMyName()
    {
        _isSaving = true;
        ShowRoom();

        try
        {
            PlayerProperty nameProperty = new(ResolveMyName(), VisibilityPropertyOptions.Member);
            PlayerProperty readyProperty = new(_readyFalse, VisibilityPropertyOptions.Member); 
            _session.CurrentPlayer.SetProperty(_nameKey, nameProperty);
            _session.CurrentPlayer.SetProperty(_readyKey, readyProperty);
            await _session.SaveCurrentPlayerDataAsync();
            
            Debug.Log($"RoomPanel: 이름 저장 - {nameProperty.Value}");
            await UnlockSessionAsync();
        }
        catch (SessionException e)
        {
            Debug.LogError($"RoomPanel: 이름 저장 실패 - {e.Error} / {e.Message}");
        }
        
        _isSaving = false;
        if (_session != null)
        {
            ShowRoom();
        }
    }

    private string ResolveMyName()
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        return user == null ? "" : user.DisplayName;
    }
    
    // 각 플레이어들에 대한 닉네임 불러오기
    private string ResolvePlayerName(IReadOnlyPlayer player)
    {
        string shortId = player.Id.Substring(0, _idLength);
        if (!player.Properties.TryGetValue(_nameKey, out PlayerProperty property))
        {
            return shortId;
        }
        return string.IsNullOrEmpty(property.Value) ? shortId : property.Value;
    }
}