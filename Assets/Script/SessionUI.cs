using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

public class SessionUI : MonoBehaviour
{
    [Header("개수 관련 지정부")]
    [SerializeField] private int _maxPlayerCount; // SO로 처리해도 될 불변의 값
    [SerializeField] private int _listSize;
    [Header("방 만들기 UI")]
    [SerializeField] private TMP_InputField _roomNameInput;
    [SerializeField] private Button _createButton;
    [Header("참가 UI")]
    [SerializeField] private TMP_InputField _joinCodeInput;
    [SerializeField] private Button _joinButton;
    [Header("방 목록 새로고침 UI")]
    [SerializeField] private Button _refreshButton;
    [Header("Room 추가 파트")]
    [SerializeField] private Button[] _sessionButtons;
    [Header("기타 사항")]
    [SerializeField] private GameObject _sessionPanelUIs;
    //[SerializeField] private TextMeshProUGUI _roomCodeText; // RoomPanel에서 할 예정
    [SerializeField] private RoomPanel _roomPanel;
    
    private TextMeshProUGUI[] _sessionButtonTexts; // GetComponentInChildren으로 받을 것
    private ISession _session;
    
    private void Awake() => CacheComponents();
    private void OnEnable()
    {
        BindRoomPanelEvents();
        BindButtonEvents();
    }
    private void Start()
    {
        BindNetworkEvents();
        ResetoreRoom();
    }

    private void OnDisable()
    {
        UnbindRoomPanelEvents();
        UnbindButtonEvents();
    }
    private void OnDestroy() => UnbindNetworkEvents();

    private void BindButtonEvents()
    {
        _createButton.onClick.AddListener(OnCreateButtonPressed);
        _joinButton.onClick.AddListener(OnJoinButtonPressed);
        _refreshButton.onClick.AddListener(OnRefreshButtonPressed);
    }

    private void UnbindButtonEvents()
    {
        _createButton.onClick.RemoveListener(OnCreateButtonPressed);
        _joinButton.onClick.RemoveListener(OnJoinButtonPressed);
        _refreshButton.onClick.RemoveListener(OnRefreshButtonPressed);
    }

    private void BindRoomPanelEvents()
    {
        _roomPanel.OnLeft += HandleRoomLeft;
    }

    private void UnbindRoomPanelEvents()
    {
        _roomPanel.OnLeft -= HandleRoomLeft;
    }

    private void BindNetworkEvents()
    {
        NetworkManager.Singleton.OnConnectionEvent += HandleConnectionEvents;
    }

    private void UnbindNetworkEvents()
    {
        if(NetworkManager.Singleton == null) return;
        
        NetworkManager.Singleton.OnConnectionEvent -= HandleConnectionEvents;
    }

    private async void OnCreateButtonPressed()
    {
        
        // 방 이름을 읽어오는 기능 - string name;
        if (!TryReadRoomName(out string roomName)) return;
        SetButtonsInteractable(false);

        try
        {
            await SignInAsync();
            // 룸 생성. 기능 묶어서 만들기. 어떤 세션에 들어가있는지 기억하면 좋으므로 필드로.
            _session = await CreateSessionAsync(roomName); // ISession이 반환형
            // 방만들기, 참가 UI들 비활성화 
            HideSessionPanel();
            // 방 참가 코드 보이기 기능
            ShowRoomPanel();
        }
        catch (ServicesInitializationException exception) // 유니티 서비스
        {
            Debug.LogError("SessionUI: " + $"이유 - {exception.Message}");
            SetButtonsInteractable(true);
        }
        catch (SessionException exception) // 세션
        {
            Debug.LogError($"SessionUI: 방 생성 실패 - {exception.Error}/{exception.Message}");
            SetButtonsInteractable(true);
        }
        catch (RequestFailedException exception) // 응답
        {
            Debug.LogError($"SessionUI: 로그인 실패 - {exception.Message}");
            SetButtonsInteractable(true);
        }
    }

    private async void OnJoinButtonPressed()
    {
        if (!TryReadRoomCode(out string roomCode)) return;
        
        SetButtonsInteractable(false);

        try
        {
            await SignInAsync();
            // 참가 시도
            _session = await MultiplayerService.Instance.JoinSessionByCodeAsync(roomCode);
            ShowRoomPanel();
            HideSessionPanel();
        }
        catch (ServicesInitializationException exception)
        {
            Debug.LogError($"SessionUI: 서비스 초기화 실패 - {exception.Message}");
            SetButtonsInteractable(true);
        }
        catch(SessionException exception)
        {
            Debug.LogError($"SessionUI: 방 참가 실패 - {exception.Error} / " +
                           $"{exception.Message}");
            SetButtonsInteractable(true);
        }
        catch(RequestFailedException exception)
        {
            Debug.LogError($"SessionUI: 로그인 실패 - {exception.Message}");
            SetButtonsInteractable(true);
        }
    }

    private async void OnRefreshButtonPressed()
    {
        SetButtonsInteractable(false);

        try
        {
            await SignInAsync();
            IList<ISessionInfo> sessions = await QuerySessionAsync();
            //Debug.Log($"SessionUI: 방 목록 - {sessions.Count}개");
            
            // sessions.Count만큼 버튼 활성화 및 정보 반영
            ShowSessionList(sessions);
        }
        catch (ServicesInitializationException exception)
        {
            Debug.LogError($"SessionUI: 서비스 초기화 실패 - {exception.Message}");
        }
        catch(SessionException exception)
        {
            Debug.LogError($"SessionUI: 방 목록 조회 실패 - {exception.Error} / " +
                           $"{exception.Message}");
        }
        catch(RequestFailedException exception)
        {
            Debug.LogError($"SessionUI: 로그인 실패 - {exception.Message}");
        }
        
        SetButtonsInteractable(true);
    }

    private void HandleConnectionEvents(NetworkManager networkManager,
                                        ConnectionEventData data)
    {
        Debug.Log($"SessionUI/HandleConnectionEvents: {data.EventType}, 클라 {data.ClientId}");
    }

    private bool TryReadRoomName(out string roomName)
    {
        roomName = _roomNameInput.text.Trim();

        if (!string.IsNullOrEmpty(roomName)) return true;
        
        Debug.LogWarning($"SessionUI/TryReadRoomName: 방 이름 적ㄱㄱ"); // 혹은 UI 발생
        return false;
    }

    private bool TryReadRoomCode(out string roomCode)
    {
        roomCode = _joinCodeInput.text.Trim();
        if (!string.IsNullOrEmpty(roomCode)) return true;
        
        Debug.LogWarning("SessionUI: 방 코드 입력 ㄱㄱ");
        return false;
    }

    private async Task<IList<ISessionInfo>> QuerySessionAsync()
    {
        QuerySessionsOptions options = new();
        options.Count = _listSize;
        FilterOption filter = new(FilterField.IsLocked, "false" ,FilterOperation.Equal);
        options.FilterOptions.Add(filter);

        // 세션 조회 결과 반환
        QuerySessionsResults results = await MultiplayerService.Instance.
                                             QuerySessionsAsync(options);
        return results.Sessions;
    }

    private async Task SignInAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log("SessionUI/SignInAsync: 로그인 완료, " +
                      $"PlayerID {AuthenticationService.Instance.PlayerId}");
        }
    }
    
    // 갖가지의 것이 들어있는 인터페이스
    private async Task<ISession> CreateSessionAsync(string roomName)
    {
        SessionOptions options = new();
        options.Name = roomName;
        options.MaxPlayers = _maxPlayerCount;
        
        IHostSession session = await MultiplayerService.Instance.
                               CreateSessionAsync(options.WithRelayNetwork());
        
        return session;
    }
    
    // 유저 버튼 연타로 인한 문제 방지용도
    private void SetButtonsInteractable(bool isInteractable)
    {
        _createButton.interactable = isInteractable;
        _joinButton.interactable = isInteractable;
        _refreshButton.interactable = isInteractable;

        for (int i = 0; i < _sessionButtons.Length; i++)
        {
            _sessionButtons[i].interactable = isInteractable;
        }
    }

    private void CacheComponents()
    {
        _sessionButtonTexts = new TextMeshProUGUI[_sessionButtons.Length];

        for (int i = 0; i < _sessionButtons.Length; i++)
        {
            _sessionButtonTexts[i] = _sessionButtons[i].GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    private void HideSessionPanel()
    {
        SetButtonsInteractable(true);
        _sessionPanelUIs.SetActive(false);
    }
    
    private void ShowRoomPanel()
    {
        //_roomCodeText.text = $"Room Code:{_session.Code}";
        _roomPanel.Open(_session);
    }

    private void ShowSessionList(IList<ISessionInfo> sessions)
    {
        for (int i = 0; i < _sessionButtons.Length; i++)
        {
            bool hasSession = i < sessions.Count;
            _sessionButtons[i].gameObject.SetActive(hasSession);
            
            if(!hasSession) continue;
            
            // 정보 넣어주기
            SetSessionButton(i, sessions[i]);
        }
    }

    private void SetSessionButton(int index, ISessionInfo info)
    {
        int playerCount = info.MaxPlayers - info.AvailableSlots;
        _sessionButtonTexts[index].text = $"{info.Name} - " +
                                          $"{playerCount} / {info.MaxPlayers}";
        string sessionID = info.Id;
        _sessionButtons[index].onClick.RemoveAllListeners();
        // 1. sessionId를 필드 변수에 두고 등록하는 함수의 매개변수를 없애기
        // 2. 익명 함수(람다식) 사용(1회성 용도일 경우)
        _sessionButtons[index].onClick.AddListener(() => 
                               OnSessionButtonClicked(sessionID)); // 입장할 방의 기능을 넣어주기
        
    }

    // 그대로 넣어줄 수는 없고 방법을 찾아 적용해야 한다.
    private async void OnSessionButtonClicked(string sessionID)
    {
        //MultiplayerService.Instance.JoinSessionByIdAsync(sessionID);
        
        SetButtonsInteractable(false);

        try
        {
            _session = await MultiplayerService.Instance.
                             JoinSessionByIdAsync(sessionID);
            ShowRoomPanel();
            HideSessionPanel();
        }
        catch (SessionException exception)
        {
            Debug.Log($"SessionID: 방 참가 실패 - {exception.Error} / " +
                      $"{exception.Message}");
            
            SetButtonsInteractable(true);
        }
    }

    private void HandleRoomLeft()
    {
        _session = null;
        _sessionPanelUIs.SetActive(true);
    }

    private void ResetoreRoom()
    {
        if (!NetworkManager.Singleton.IsListening) return;

        _session = MultiplayerService.Instance.Sessions.Values.FirstOrDefault();
        if (_session == null) return;
        
        HideSessionPanel();
        ShowRoomPanel();
    }
}