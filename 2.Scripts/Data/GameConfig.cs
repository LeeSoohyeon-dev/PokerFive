using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "Poker Duel/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("=== 베팅 설정 ===")]
    public int BetOption1 = 200;
    
    public int BetOption2 = 250;
    
    public int BetOption3 = 300;

    [Header("=== 타이머 설정 ===")]
    public float BettingTimerDuration = 15f;
    
    public float ResponseTimerDuration = 10f;
    
    public float MatchingTimeout = 30f;

    [Header("=== 매치 설정 ===")]
    public int MaxRounds = 5;
    
    public int WinsNeeded = 3;
    
    public int MatchEntryCost = 100;
    
    public int StartingChips = 1000;

    [Header("=== 애니메이션 설정 ===")]
    public float CardDealDuration = 0.3f;
    
    public float CardFlipDuration = 0.4f;
    
    public float BetSelectAnimDuration = 0.2f;
    
    public float ChipMoveDuration = 0.4f;
    
    public float RoundResultDuration = 2f;

    [Header("=== 네트워크 설정 ===")]
    public string ServerAddress = "127.0.0.1";
    
    public int ServerPort = 10000;
    
    public float HeartbeatInterval = 5f;
    
    public int ReconnectAttempts = 3;

    [Header("=== UI 설정 ===")]
    public float ToastDuration = 2f;

    private static GameConfig instance;
    
    public static GameConfig Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<GameConfig>("GameConfig");
                
                if (instance == null)
                {
                    instance = CreateInstance<GameConfig>();
                }
            }
            return instance;
        }
    }

    public int[] GetBetOptions()
    {
        return new int[] { BetOption1, BetOption2, BetOption3 };
    }

    public int GetDefaultBet()
    {
        return BetOption1;
    }
}
