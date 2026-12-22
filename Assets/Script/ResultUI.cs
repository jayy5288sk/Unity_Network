using TMPro;
using Unity.Netcode;
using UnityEngine;

public class ResultUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _resultText;

    private void Start() => ShowScore();

    private void ShowScore()
    {
        // 값 받아오기
        NetworkObject player = NetworkManager.Singleton.LocalClient.PlayerObject;
        PlayerStats stats = player.GetComponent<PlayerStats>();
        _resultText.text = $"Score: {stats.Score}";
    }
}
