using Unity.Netcode;
using UnityEngine;

public class PlayerHitEffect : NetworkBehaviour
{
    [Rpc(SendTo.ClientsAndHost)]
    public void PlayEffectRPC()
    {
        // 파티클 활성화 or 애니메이션으로 색깔을 바꾸기
        Debug.Log("공습경보! 공습경보!!");
    }
}
