using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine;
using TMPro;

public class RecordSaver : MonoBehaviour
{
    [SerializeField] private string _userPath = "users";
    [SerializeField] private TextMeshProUGUI _recordText;

    public async void Save(MatchResult result)
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        
        try
        {
            //PlayerRecord record = new();
            PlayerRecord record = await LoadRecordAsync(user.UserId);
            record.AddResult(user.DisplayName, result);
            
            // 저장 기능
            await SaveRecordAsync(user.UserId, record);
            ShowRecord(record);
            
            Debug.Log($"RecordSaver: 전적 저장 - {record.Wins}승 / {record.Loses}패");
        }
        catch (DatabaseException e)
        {
            Debug.LogError($"RecordSaver: 전적 저장 실패 - {e.InnerException?.Message ?? e.Message}");
        }
        catch (FirebaseException e)
        {
            Debug.LogError($"RecordSaver: 전적 저장 실패 - {e.Message}");            
        }
    }

    private async Task<PlayerRecord> LoadRecordAsync(string userId)
    {
        DataSnapshot snapshot = await GetUserReference(userId).GetValueAsync();
        if (!snapshot.Exists) return new PlayerRecord(); // 저장된 것이 없다면
        
        return JsonUtility.FromJson<PlayerRecord>(snapshot.GetRawJsonValue());
    }

    private async Task SaveRecordAsync(string userId, PlayerRecord record)
    {
        // json 변환
        string json = JsonUtility.ToJson(record);
        // await 후 ref 접근 → json 기준 저장
        await GetUserReference(userId).SetRawJsonValueAsync(json);
    }

    private void ShowRecord(PlayerRecord record)
    {
        _recordText.text = $"{record.Wins} Wins / {record.Loses} Losses";
    }

    private DatabaseReference GetUserReference(string userId)
    {
        return FirebaseDatabase.DefaultInstance.GetReference(_userPath).Child(userId); // 접근
    }
}