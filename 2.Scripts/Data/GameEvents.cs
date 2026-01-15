using System;


public static class GameEvents
{
    
    public static event Action<bool> OnConnectionStateChanged;
    
    public static event Action OnConnected;
    
    public static event Action<string> OnDisconnected;
    
    public static event Action<string> OnConnectionError;
    

    
    public static event Action OnMatchingStarted;
    
    public static event Action OnMatchingCancelled;
    
    public static event Action<PlayerInfo> OnMatchFound;
    
    public static event Action OnMatchTimeout;
    
    public static event Action<float> OnMatchingTimerUpdate;
    

    
    public static event Action<MatchInfo> OnGameStart;
    
    public static event Action<int> OnRoundStart;
    
    public static event Action<Card[], HandEvaluation> OnCardsDealt;
    
    public static event Action<RoundPhase> OnRoundPhaseChanged;
    
    public static event Action<MatchResultInfo> OnGameEnd;
    

    
    public static event Action<float> OnBettingTimerStart;
    
    public static event Action<float> OnBettingTimerUpdate;
    
    public static event Action<BetAmount> OnMyBetSelected;
    
    public static event Action OnWaitingOpponentBet;
    
    public static event Action<int, int> OnBetsRevealed;
    
    public static event Action<int, float> OnResponseRequired;
    
    public static event Action<float> OnResponseTimerUpdate;
    
    public static event Action<BettingResponse> OnMyResponseSelected;
    
    public static event Action OnWaitingOpponentResponse;
    
    public static event Action<bool> OnFoldResult;
    

    
    public static event Action<int> OnOpponentCardSubmitted;
    
    public static event Action<Card[]> OnBothPlayersReady;
    
    public static event Action<Card[], Card[], HandEvaluation, HandEvaluation> OnShowdown; 
    
    public static event Action<RoundResultInfo> OnRoundResult;
    
    public static event Action<int, int> OnScoreUpdate;
    
    public static event Action<int, int> OnChipsChanged;
    
    public static event Action<int> OnPotUpdate;
    

    
    public static event Action<GamePhase> OnScreenChangeRequest;
    
    public static event Action<string, string, Action> OnPopupRequest;
    
    public static event Action<bool, string> OnLoadingRequest;
    
    public static event Action<string> OnToastMessage;
    

    
    public static event Action OnOpponentDisconnected;
    
    public static event Action OnOpponentReconnected;
    


    public static void InvokeConnectionStateChanged(bool connected) => OnConnectionStateChanged?.Invoke(connected);
    public static void InvokeConnected() => OnConnected?.Invoke();
    public static void InvokeDisconnected(string reason) => OnDisconnected?.Invoke(reason);
    public static void InvokeConnectionError(string error) => OnConnectionError?.Invoke(error);

    public static void InvokeMatchingStarted() => OnMatchingStarted?.Invoke();
    public static void InvokeMatchingCancelled() => OnMatchingCancelled?.Invoke();
    public static void InvokeMatchFound(PlayerInfo opponent) => OnMatchFound?.Invoke(opponent);
    public static void InvokeMatchTimeout() => OnMatchTimeout?.Invoke();
    public static void InvokeMatchingTimerUpdate(float remaining) => OnMatchingTimerUpdate?.Invoke(remaining);

    public static void InvokeGameStart(MatchInfo match) => OnGameStart?.Invoke(match);
    public static void InvokeRoundStart(int roundNumber) => OnRoundStart?.Invoke(roundNumber);
    public static void InvokeCardsDealt(Card[] cards, HandEvaluation evaluation) => OnCardsDealt?.Invoke(cards, evaluation);
    public static void InvokeRoundPhaseChanged(RoundPhase phase) => OnRoundPhaseChanged?.Invoke(phase);
    public static void InvokeGameEnd(MatchResultInfo result) => OnGameEnd?.Invoke(result);

    public static void InvokeBettingTimerStart(float duration) => OnBettingTimerStart?.Invoke(duration);
    public static void InvokeBettingTimerUpdate(float remaining) => OnBettingTimerUpdate?.Invoke(remaining);
    public static void InvokeMyBetSelected(BetAmount amount) => OnMyBetSelected?.Invoke(amount);
    public static void InvokeWaitingOpponentBet() => OnWaitingOpponentBet?.Invoke();
    public static void InvokeBetsRevealed(int myBet, int opponentBet) => OnBetsRevealed?.Invoke(myBet, opponentBet);
    public static void InvokeResponseRequired(int callAmount, float timerDuration) => OnResponseRequired?.Invoke(callAmount, timerDuration);
    public static void InvokeResponseTimerUpdate(float remaining) => OnResponseTimerUpdate?.Invoke(remaining);
    public static void InvokeMyResponseSelected(BettingResponse response) => OnMyResponseSelected?.Invoke(response);
    public static void InvokeWaitingOpponentResponse() => OnWaitingOpponentResponse?.Invoke();
    public static void InvokeFoldResult(bool iDidFold) => OnFoldResult?.Invoke(iDidFold);

    public static void InvokeOpponentCardSubmitted(int cardCount) => OnOpponentCardSubmitted?.Invoke(cardCount);
    public static void InvokeBothPlayersReady(Card[] opponentCards) => OnBothPlayersReady?.Invoke(opponentCards);
    public static void InvokeShowdown(Card[] myCards, Card[] opponentCards, HandEvaluation myHand, HandEvaluation opponentHand) 
        => OnShowdown?.Invoke(myCards, opponentCards, myHand, opponentHand);
    public static void InvokeRoundResult(RoundResultInfo result) => OnRoundResult?.Invoke(result);
    public static void InvokeScoreUpdate(int myWins, int opponentWins) => OnScoreUpdate?.Invoke(myWins, opponentWins);
    public static void InvokeChipsChanged(int myChips, int opponentChips) => OnChipsChanged?.Invoke(myChips, opponentChips);
    public static void InvokePotUpdate(int pot) => OnPotUpdate?.Invoke(pot);

    public static void InvokeScreenChangeRequest(GamePhase phase) => OnScreenChangeRequest?.Invoke(phase);
    public static void InvokePopupRequest(string title, string message, Action onConfirm = null) 
        => OnPopupRequest?.Invoke(title, message, onConfirm);
    public static void InvokeLoadingRequest(bool show, string message = "") => OnLoadingRequest?.Invoke(show, message);
    public static void InvokeToastMessage(string message) => OnToastMessage?.Invoke(message);

    public static void InvokeOpponentDisconnected() => OnOpponentDisconnected?.Invoke();
    public static void InvokeOpponentReconnected() => OnOpponentReconnected?.Invoke();



    public static void ClearAllSubscribers()
    {
        OnConnectionStateChanged = null;
        OnConnected = null;
        OnDisconnected = null;
        OnConnectionError = null;
        
        OnMatchingStarted = null;
        OnMatchingCancelled = null;
        OnMatchFound = null;
        OnMatchTimeout = null;
        OnMatchingTimerUpdate = null;
        
        OnGameStart = null;
        OnRoundStart = null;
        OnCardsDealt = null;
        OnRoundPhaseChanged = null;
        OnGameEnd = null;
        
        OnBettingTimerStart = null;
        OnBettingTimerUpdate = null;
        OnMyBetSelected = null;
        OnWaitingOpponentBet = null;
        OnBetsRevealed = null;
        OnResponseRequired = null;
        OnResponseTimerUpdate = null;
        OnMyResponseSelected = null;
        OnWaitingOpponentResponse = null;
        OnFoldResult = null;
        
        OnOpponentCardSubmitted = null;
        OnBothPlayersReady = null;
        OnShowdown = null;
        OnRoundResult = null;
        OnScoreUpdate = null;
        OnChipsChanged = null;
        OnPotUpdate = null;
        
        OnScreenChangeRequest = null;
        OnPopupRequest = null;
        OnLoadingRequest = null;
        OnToastMessage = null;
        
        OnOpponentDisconnected = null;
        OnOpponentReconnected = null;
    }

}
