using TMPro;
using Unity.Netcode;
using UnityEditor.VersionControl;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ResultUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _resultText;
    [SerializeField] private RecordSaver _recordSaver;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private TextMeshProUGUI _confirmText;
    [SerializeField] private string _lobbySceneName;
    
    /*private void Start() => ShowScore();

    private void ShowScore()
    {
        // 값 받아오기
        NetworkObject player = NetworkManager.Singleton.LocalClient.PlayerObject;
        PlayerStats stats = player.GetComponent<PlayerStats>();
        _resultText.text = $"Score: {stats.Score}";
    }*/

    private void OnEnable()=>BindButtonEvents();
    private void Start() => InitResult();
    private void OnDisable() => UnbindButtonEvents();
    
    private void InitResult()
    {
        MatchResult result = ResolveResult();
    
        ShowResult(result);
        
        _recordSaver.Save(result);
    }
    
    private void ShowResult(MatchResult result)
    {
        _resultText.text = $"{result} - MyScore: {ResolveScore()}";
    }

    private MatchResult ResolveResult()
    {
        int myScore = ResolveScore();
        MatchResult result = MatchResult.Win;

        foreach (NetworkObject player in NetworkManager.Singleton.SpawnManager.PlayerObjects)
        {
            if (player.IsOwner) continue;
            
            int score = player.GetComponent<PlayerStats>().Score;
            if (score > myScore) return MatchResult.Lose;
            if (score == myScore) return MatchResult.Draw;
        }
        
        return result;
    }

    private int ResolveScore()
    {
        NetworkObject player = NetworkManager.Singleton.LocalClient.PlayerObject;

        return player.GetComponent<PlayerStats>().Score;
    }

    private void BindButtonEvents()
    {
        _confirmButton.onClick.AddListener(OnConfirmButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _confirmButton.onClick.RemoveListener(OnConfirmButtonClicked);
    }
    
    private void OnConfirmButtonClicked()
    {
        // 서버면 ReturnToRoom();
        if (NetworkManager.Singleton.IsServer)
        {
            ReturnToRoom();
            return;
        }
        
        // 호스트 연결 끊어질 시 홀로 로비로 이동
        if (!NetworkManager.Singleton.IsListening)
        {
            SceneManager.LoadScene(_lobbySceneName);
            return;
        }
        
        _confirmText.text = "Waiting for Host..";
    }
    
    private void ReturnToRoom()
    {
        SceneEventProgressStatus status = NetworkManager
                                          .Singleton
                                          .SceneManager
                                          .LoadScene(_lobbySceneName, 
                                              LoadSceneMode.Single);

        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogError($"ResultUI: 방 복귀 실패 - {status}");
            return;
        }
        
        DespawnPlayers();
    }
    
    private void DespawnPlayers()
    {
        foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null) continue;
            client.PlayerObject.Despawn();
        }
    }
}