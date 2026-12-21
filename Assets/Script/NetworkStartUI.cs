using System.Threading.Tasks;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

public class NetworkStartUI : MonoBehaviour
{
    private const int MAX_CONNECTIONS = 3;
    private const string CONNECTION_TYPE = "dtls"; // 틀리면 안된다.
    
    [SerializeField] private Button _hostButton;
    [SerializeField] private Button _clientButton;

    [SerializeField] private TMP_InputField _joinCodeInput;

    private UnityTransport _transport;
    
    private void OnEnable() => BindEvents();

    private void Start()
    {
        CacheComponents();
        BindNetworkEvents();
    }
    private void OnDisable() => UnbindEvents();
    private void OnDestroy() => UnbindNetworkEvents();
    
    private void BindEvents()
    {
        _hostButton.onClick.AddListener(OnHostButtonClicked);
        _clientButton.onClick.AddListener(OnClientButtonClicked);
    }

    private void UnbindEvents()
    {
        _hostButton.onClick.RemoveListener(OnHostButtonClicked);
        _clientButton.onClick.RemoveListener(OnClientButtonClicked);
    }
    
    // 크게 바뀌어야 할 부분 1
    private async void OnHostButtonClicked()
    {
        /*// 호스트 시작
        if (!NetworkManager.Singleton.StartHost()) return;
        // UI GO 비활성화
        gameObject.SetActive(false);*/
        
        SetButtonInteractable(false); // 중복으로 기능이 실행되므로 막아야 한다.

        try
        {
            await SignInAsync();
            string joinCode = await StartHostWithRelayAsync();
            _joinCodeInput.text = $"join Code: {joinCode}";
            HideStartButton();
            Debug.Log($"NetworkStartUI: 호스트 시작, 참여코드 - [{joinCode}]");
        }

        catch (ServicesCreationException exception)
        {
            Debug.LogError($"NetworkStartUI: 서비스 초기화 실패 - [{exception.Message}]");
            SetButtonInteractable(true);
        }

        catch (RequestFailedException exception)
        {
            Debug.LogError($"NetworkStartUI: 호스트 시작 실패 - [{exception.Message}]");
            SetButtonInteractable(true);
        }
    }
    
    // 크게 바뀌어야 할 부분 2
    private async void OnClientButtonClicked()
    {
        /*// 클라이언트 시작
        if (!NetworkManager.Singleton.StartClient()) return;
        // UI GO 비활성화
        gameObject.SetActive(false);*/
        
        // Input field에서 받다보니 공백이나 탭, 대행문자를 잘라야 한다
        string joinCode = _joinCodeInput.text.Trim();

        if (string.IsNullOrEmpty(joinCode))
        {
            Debug.LogWarning("참가 코드를 입력 안하고 뭐함?");
            return;
        }
        
        SetButtonInteractable(false);

        try
        {
            await SignInAsync();
            await StartClientWithRelayAsync(joinCode);
            _joinCodeInput.text = $"join Code: {joinCode}";
            HideStartButton();
        }

        catch (ServicesInitializationException exception)
        {
            Debug.LogError($"NetworkStartUI: 서비스 초기화 실패 - [{exception.Message}]");
            SetButtonInteractable(true);
        }
        catch (RelayServiceException exception)
        {
            Debug.LogError($"NetworkStartUI: 참가 실패 - [{exception.Message}]");
            SetButtonInteractable(true);
        }
        catch (RequestFailedException exception)
        {
            Debug.LogError($"NetworkStartUI: 클라이언트 시작 실패 - [{exception.Message}]");
            SetButtonInteractable(true);
        }
    }

    private void HideStartButton()
    {
        _hostButton.gameObject.SetActive(false);
        _clientButton.gameObject.SetActive(false);
    }

    private void SetButtonInteractable(bool isInteractable)
    {
        _hostButton.interactable = isInteractable;
        _clientButton.interactable = isInteractable;
    }
    
    private void BindNetworkEvents()
    {
        NetworkManager.Singleton.OnConnectionEvent += HandleConnectionEvent;
    }
    
    private void UnbindNetworkEvents()
    {
        if(NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnConnectionEvent -= HandleConnectionEvent;
    }

    private void HandleConnectionEvent(NetworkManager networkManager, ConnectionEventData eventData)
    {
        Debug.Log($"NetworkStartUI : 접속 - {eventData.EventType}, 클라이언트 {eventData.ClientId}");
    }

    private async Task<string> StartHostWithRelayAsync()
    {
        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MAX_CONNECTIONS);
        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        
        _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, CONNECTION_TYPE));
        NetworkManager.Singleton.StartHost();

        return joinCode;
    }

    private async Task StartClientWithRelayAsync(string joinCode)
    {
        JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
        
        _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, CONNECTION_TYPE));
        NetworkManager.Singleton.StartClient();
    }
    
    private async Task SignInAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized) //초기화가 안된 상태라면
        {
            await UnityServices.InitializeAsync(); // 초기화를 하라고 해야 한다.
        }

        if (!AuthenticationService.Instance.IsSignedIn) // 로그인이 안되었을 때
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync(); 
            Debug.Log($"NetworkStartUI: 로그인 완료 ▶ {AuthenticationService.Instance.PlayerId}");
        }
    }
    
    private void CacheComponents()
    {
        _transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
    }
}