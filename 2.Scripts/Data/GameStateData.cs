using System;
using System.Collections.Generic;


public enum GamePhase
{
    Lobby,
    Matching,
    Playing,
    Result
}

public enum RoundPhase
{
    Waiting,
    Dealing,
    Betting,
    WaitingBet,
    Responding,
    WaitingResponse,
    Showdown,
    RoundResult
}

[Serializable]
public class MatchInfo
{
    public string MatchId;

    public PlayerInfo MyPlayer;

    public PlayerInfo OpponentPlayer;

    public int CurrentRound;

    public const int MaxRounds = 5;

    public const int WinsNeeded = 3;

    public int MyWins;

    public int OpponentWins;

    public DateTime StartTime;

    public bool IsMatchOver => MyWins >= WinsNeeded || OpponentWins >= WinsNeeded || CurrentRound > MaxRounds;

    public bool? AmIWinner
    {
        get
        {
            if (!IsMatchOver) return null;
            if (MyWins > OpponentWins) return true;
            if (OpponentWins > MyWins) return false;
            return null;
        }
    }

    public MatchInfo()
    {
        CurrentRound = 1;
        MyWins = 0;
        OpponentWins = 0;
        StartTime = DateTime.Now;
    }

    public string GetScoreText() => $"{MyWins} - {OpponentWins}";
}

[Serializable]
public class RoundState
{
    public RoundPhase Phase;

    public Card[] MyCards;

    public Card[] OpponentCards;

    public HandEvaluation MyHandEvaluation;

    public HandEvaluation OpponentHandEvaluation;

    public int MyBet;

    public int OpponentBet;

    public bool NeedToRespond;

    public bool OpponentNeedToRespond;

    public bool IFolded;

    public bool OpponentFolded;

    public int Pot;

    public RoundResult Result;

    public float RemainingTime;

    public RoundState()
    {
        Phase = RoundPhase.Waiting;
        MyCards = new Card[5];
        MyBet = 0;
        OpponentBet = 0;
        Pot = 0;
        IFolded = false;
        OpponentFolded = false;
    }

    public void Reset()
    {
        Phase = RoundPhase.Waiting;
        MyCards = new Card[5];
        OpponentCards = null;
        MyHandEvaluation = default;
        OpponentHandEvaluation = default;
        MyBet = 0;
        OpponentBet = 0;
        Pot = 0;
        NeedToRespond = false;
        OpponentNeedToRespond = false;
        IFolded = false;
        OpponentFolded = false;
        RemainingTime = 0;
    }
}

[Serializable]
public class GameState
{
    public GamePhase Phase;

    public MatchInfo Match;

    public RoundState CurrentRound;

    public PlayerInfo MyProfile;

    public int MyCoins;

    public bool IsConnected;

    public DateTime? MatchingStartTime;

    public GameState()
    {
        Phase = GamePhase.Lobby;
        IsConnected = false;
        MyCoins = 1000;
    }

    public void StartNewMatch(MatchInfo matchInfo)
    {
        Match = matchInfo;
        CurrentRound = new RoundState();
        Phase = GamePhase.Playing;
    }

    public void ReturnToLobby()
    {
        Phase = GamePhase.Lobby;
        Match = null;
        CurrentRound = null;
        MatchingStartTime = null;
    }
}

[Serializable]
public class RoundResultInfo
{
    public int RoundNumber;
    public RoundResult Result;
    public HandEvaluation MyHand;
    public HandEvaluation OpponentHand;
    public Card[] MyCards;
    public Card[] OpponentCards;
    public int ChipChange;
    public int MyTotalWins;
    public int OpponentTotalWins;

    public string ResultMessage
    {
        get
        {
            if (Result == RoundResult.Win)
                return $"{MyHand} > {OpponentHand}";
            else if (Result == RoundResult.Lose)
                return $"{MyHand} < {OpponentHand}";
            else
                return $"{MyHand} = {OpponentHand}";
        }
    }
}

[Serializable]
public class MatchResultInfo
{
    public bool IsWinner;
    public int MyFinalWins;
    public int OpponentFinalWins;
    public int TotalChipChange;
    public List<RoundResultInfo> RoundResults;

    public MatchResultInfo()
    {
        RoundResults = new List<RoundResultInfo>();
    }

    public string GetFinalScoreText() => $"{MyFinalWins}-{OpponentFinalWins}";
}
