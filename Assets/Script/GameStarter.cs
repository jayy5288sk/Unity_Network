using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameStarter : MonoBehaviour
{
    [SerializeField] private string GameSceneName = "GameScene";
    /*[SerializeField] private Button _startButton;

    private void OnEnable() => BindButtonEvents();
    private void Start() => BindNetworkEvents();
    private void OnDisable() => UnbindButtonEvents();
    private void OnDestroy() => UnbindNetworkEvents();
    
    private void BindNetworkEvents()
    {
        NetworkManager.Singleton.OnServerStarted += ShowStartButton;
    }

    private void UnbindNetworkEvents()
    {
        NetworkManager.Singleton.OnServerStarted -= ShowStartButton;
    }

    private void OnStartGameButtonClicked()
    {
        GameStart();
    }*/
    
    /*private void ShowStartButton()
    {
        _startButton.gameObject.SetActive(true);
    }

    private void BindButtonEvents()
    {
        _startButton.onClick.AddListener(OnStartGameButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _startButton.onClick.RemoveListener(OnStartGameButtonClicked);
    }*/
    
    public void GameStart()
    {
        SceneEventProgressStatus status = NetworkManager.Singleton.
                                          SceneManager.LoadScene(GameSceneName, 
                                          LoadSceneMode.Single);

        if (status == SceneEventProgressStatus.Started) return;

        Debug.LogWarning($"GameStarter: 게임 Scene 로드 실패 - {status}");
    }
}