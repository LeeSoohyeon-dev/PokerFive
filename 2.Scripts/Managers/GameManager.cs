using System;
using UnityEngine;
using Cysharp.Threading.Tasks;


public class GameManager : MonoBehaviour
{

    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeGameState();
        }
        else
        {
            Destroy(gameObject);
        }
    }



    private bool profileSetupDoneThisSession;

    public GameState CurrentState { get; private set; }

    public GamePhase CurrentPhase => CurrentState?.Phase ?? GamePhase.Lobby;

    public RoundState CurrentRound => CurrentState?.CurrentRound;

    public MatchInfo CurrentMatch => CurrentState?.Match;



    private void InitializeGameState()
    {
        CurrentState = new GameState();
        LoadPlayerProfile();
    }

    private void LoadPlayerProfile()
    {
        CurrentState.MyProfile = new PlayerInfo
        {
            PlayerId = PlayerPrefs.GetString("PlayerId", ""),
            Nickname = PlayerPrefs.GetString("Nickname", ""),
            AvatarIndex = PlayerPrefs.GetInt("AvatarIndex", 0),
            Chips = PlayerPrefs.GetInt("Chips", GameConfig.Instance?.StartingChips ?? 1000)
        };

        CurrentState.MyCoins = PlayerPrefs.GetInt("Coins", 1000);
        
        if (CurrentState.MyCoins <= 0)
        {
            CurrentState.MyCoins = 1000;
            PlayerPrefs.SetInt("Coins", 1000);
            PlayerPrefs.Save();
        }
        
        profileSetupDoneThisSession = false;
    }

    public void SavePlayerProfile()
    {
        if (CurrentState.MyProfile != null)
        {
            PlayerPrefs.SetString("PlayerId", CurrentState.MyProfile.PlayerId);
            PlayerPrefs.SetString("Nickname", CurrentState.MyProfile.Nickname);
            PlayerPrefs.SetInt("AvatarIndex", CurrentState.MyProfile.AvatarIndex);
            PlayerPrefs.SetInt("Chips", CurrentState.MyProfile.Chips);
        }
        PlayerPrefs.SetInt("Coins", CurrentState.MyCoins);
        PlayerPrefs.Save();
    }

    public bool NeedsProfileSetup()
    {
        return !profileSetupDoneThisSession;
    }



    private void OnEnable()
    {
        GameEvents.OnMatchFound += HandleMatchFound;
        GameEvents.OnCardsDealt += HandleCardsDealt;
        GameEvents.OnBetsRevealed += HandleBetsRevealed;
        GameEvents.OnShowdown += HandleShowdown;
        GameEvents.OnRoundResult += HandleRoundResult;
        GameEvents.OnGameEnd += HandleGameEnd;
        GameEvents.OnFoldResult += HandleFoldResult;
    }

    private void OnDisable()
    {
        GameEvents.OnMatchFound -= HandleMatchFound;
        GameEvents.OnCardsDealt -= HandleCardsDealt;
        GameEvents.OnBetsRevealed -= HandleBetsRevealed;
        GameEvents.OnShowdown -= HandleShowdown;
        GameEvents.OnRoundResult -= HandleRoundResult;
        GameEvents.OnGameEnd -= HandleGameEnd;
        GameEvents.OnFoldResult -= HandleFoldResult;
    }

    private void OnApplicationQuit()
    {
        SavePlayerProfile();
    }



    public void ChangePhase(GamePhase newPhase)
    {
        CurrentState.Phase = newPhase;
        GameEvents.InvokeScreenChangeRequest(newPhase);
    }



    public void StartMatching()
    {
        if (CurrentState.MyCoins < GameConfig.Instance.MatchEntryCost)
        {
            GameEvents.InvokeToastMessage("코인이 부족합니다!");
            return;
        }

        CurrentState.Phase = GamePhase.Matching;
        CurrentState.MatchingStartTime = DateTime.Now;

        GameEvents.InvokeScreenChangeRequest(GamePhase.Matching);

        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.StartMatchmaking();
        }

        StartMatchingTimer().Forget();
    }

    public void CancelMatching()
    {
        if (CurrentState.Phase == GamePhase.Matching)
        {
            INetworkClient networkClient = GetNetworkClient();
            if (networkClient != null && networkClient.IsConnected)
            {
                var packet = PacketSerializer.CreateCancelMatchPacket();
                networkClient.SendPacket(packet);
            }

            CurrentState.Phase = GamePhase.Lobby;
            CurrentState.MatchingStartTime = null;
            GameEvents.InvokeMatchingCancelled();
            GameEvents.InvokeScreenChangeRequest(GamePhase.Lobby);
        }
    }

    private async UniTaskVoid StartMatchingTimer()
    {
        float elapsed = 0f;
        float timeout = GameConfig.Instance.MatchingTimeout;

        while (CurrentState.Phase == GamePhase.Matching && elapsed < timeout)
        {
            elapsed += Time.deltaTime;
            GameEvents.InvokeMatchingTimerUpdate(timeout - elapsed);
            await UniTask.Yield();
        }

        if (CurrentState.Phase == GamePhase.Matching)
        {
            CancelMatching();
            GameEvents.InvokeMatchTimeout();
        }
    }

    private INetworkClient GetNetworkClient()
    {
        if (NetworkManager.Instance != null)
            return NetworkManager.Instance;
        
        Debug.LogError("[GameManager] NetworkManager를 찾을 수 없습니다! 씬에 NetworkManager GameObject가 있는지 확인하세요.");
        return null;
    }



    private void HandleMatchFound(PlayerInfo opponent)
    {
        CurrentState.MyCoins -= GameConfig.Instance.MatchEntryCost;

        var matchInfo = new MatchInfo
        {
            MatchId = Guid.NewGuid().ToString(),
            MyPlayer = CurrentState.MyProfile,
            OpponentPlayer = opponent,
            CurrentRound = 1
        };

        CurrentState.StartNewMatch(matchInfo);

        GameEvents.InvokeGameStart(matchInfo);
        
        DelayGamePanelTransition().Forget();
    }
    
    private async UniTaskVoid DelayGamePanelTransition()
    {
        await UniTask.Delay(TimeSpan.FromSeconds(0.5f));
        GameEvents.InvokeScreenChangeRequest(GamePhase.Playing);
    }

    private void HandleCardsDealt(Card[] cards, HandEvaluation evaluation)
    {
        if (CurrentState.CurrentRound == null) return;

        CurrentState.CurrentRound.MyCards = cards;
        CurrentState.CurrentRound.MyHandEvaluation = evaluation;
        CurrentState.CurrentRound.Phase = RoundPhase.Betting;

        GameEvents.InvokeRoundPhaseChanged(RoundPhase.Betting);
    }

    private void HandleBetsRevealed(int myBet, int opponentBet)
    {
        if (CurrentState.CurrentRound == null) return;

        CurrentState.CurrentRound.MyBet = myBet;
        CurrentState.CurrentRound.OpponentBet = opponentBet;
        CurrentState.CurrentRound.Pot = myBet + opponentBet;

        GameEvents.InvokePotUpdate(CurrentState.CurrentRound.Pot);
    }

    private void HandleShowdown(Card[] myCards, Card[] opponentCards, 
        HandEvaluation myHand, HandEvaluation opponentHand)
    {
        if (CurrentState.CurrentRound == null) return;

        CurrentState.CurrentRound.OpponentCards = opponentCards;
        CurrentState.CurrentRound.OpponentHandEvaluation = opponentHand;
        CurrentState.CurrentRound.Phase = RoundPhase.Showdown;

        GameEvents.InvokeRoundPhaseChanged(RoundPhase.Showdown);
    }

    private void HandleFoldResult(bool iDidFold)
    {
        if (CurrentState.CurrentRound == null) return;

        if (iDidFold)
        {
            CurrentState.CurrentRound.IFolded = true;
            CurrentState.CurrentRound.Result = RoundResult.Lose;
        }
        else
        {
            CurrentState.CurrentRound.OpponentFolded = true;
            CurrentState.CurrentRound.Result = RoundResult.Win;
        }
    }

    private void HandleRoundResult(RoundResultInfo result)
    {
        if (CurrentState.Match == null) return;

        CurrentState.MyProfile.Chips += result.ChipChange;

        if (result.Result == RoundResult.Win)
            CurrentState.Match.MyWins++;
        else if (result.Result == RoundResult.Lose)
            CurrentState.Match.OpponentWins++;

        result.RoundNumber = CurrentState.Match.CurrentRound;
        result.MyTotalWins = CurrentState.Match.MyWins;
        result.OpponentTotalWins = CurrentState.Match.OpponentWins;

        GameEvents.InvokeScoreUpdate(CurrentState.Match.MyWins, CurrentState.Match.OpponentWins);
        GameEvents.InvokeChipsChanged(CurrentState.MyProfile.Chips, 
            CurrentState.Match.OpponentPlayer?.Chips ?? 0);

        CurrentState.CurrentRound.Phase = RoundPhase.RoundResult;
        GameEvents.InvokeRoundPhaseChanged(RoundPhase.RoundResult);

        CheckMatchEnd();
    }

    private void HandleGameEnd(MatchResultInfo result)
    {
        CurrentState.Phase = GamePhase.Result;
        SavePlayerProfile();
    }



    public void StartNextRound()
    {
        if (CurrentState.Match == null || CurrentState.Match.IsMatchOver)
        {
            return;
        }

        CurrentState.Match.CurrentRound++;
        CurrentState.CurrentRound.Reset();

        GameEvents.InvokeRoundStart(CurrentState.Match.CurrentRound);
    }

    public void SelectBet(BetAmount amount)
    {
        if (CurrentState.CurrentRound?.Phase != RoundPhase.Betting)
        {
            return;
        }

        CurrentState.CurrentRound.MyBet = (int)amount;
        CurrentState.CurrentRound.Phase = RoundPhase.WaitingBet;

        GameEvents.InvokeMyBetSelected(amount);
        GameEvents.InvokeRoundPhaseChanged(RoundPhase.WaitingBet);
    }

    public void Respond(BettingResponse response)
    {
        if (CurrentState.CurrentRound?.Phase != RoundPhase.Responding)
        {
            return;
        }

        GameEvents.InvokeMyResponseSelected(response);

        if (response == BettingResponse.Fold)
        {
            CurrentState.CurrentRound.IFolded = true;
            GameEvents.InvokeFoldResult(true);
        }
        else
        {
            CurrentState.CurrentRound.MyBet = CurrentState.CurrentRound.OpponentBet;
        }
    }

    private void CheckMatchEnd()
    {
        if (CurrentState.Match == null) return;

        if (CurrentState.Match.IsMatchOver)
        {
            var result = new MatchResultInfo
            {
                IsWinner = CurrentState.Match.MyWins > CurrentState.Match.OpponentWins,
                MyFinalWins = CurrentState.Match.MyWins,
                OpponentFinalWins = CurrentState.Match.OpponentWins,
                TotalChipChange = CurrentState.MyProfile.Chips - GameConfig.Instance.StartingChips
            };

            GameEvents.InvokeGameEnd(result);
        }
    }

    public void ReturnToLobby()
    {
        CurrentState.ReturnToLobby();
        SavePlayerProfile();
        GameEvents.InvokeScreenChangeRequest(GamePhase.Lobby);
    }

    public void Rematch()
    {
        CurrentState.ReturnToLobby();
        StartMatching();
    }



    public void SetProfile(string nickname, int avatarIndex)
    {
        if (CurrentState.MyProfile == null)
            CurrentState.MyProfile = new PlayerInfo();

        CurrentState.MyProfile.Nickname = nickname;
        CurrentState.MyProfile.AvatarIndex = avatarIndex;

        if (string.IsNullOrEmpty(CurrentState.MyProfile.PlayerId))
            CurrentState.MyProfile.PlayerId = Guid.NewGuid().ToString();

        profileSetupDoneThisSession = true;
        SavePlayerProfile();
    }

    public void AddCoins(int amount)
    {
        CurrentState.MyCoins += amount;
        SavePlayerProfile();
    }

}
