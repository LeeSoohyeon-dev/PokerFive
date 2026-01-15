using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;


public enum CardPlayPhase
{
    Selecting,
    Betting,
    WaitingBet,
    WaitingForOpponent,
    Showdown,
    RoundEnd
}

public class GamePanelController : BasePanel
{
    [Header("상단 영역 (Top Info)")]
    [SerializeField] private Image myAvatarImage;
    [SerializeField] private TMP_Text myNicknameText;
    [SerializeField] private TMP_Text myChipsText;
    
    [SerializeField] private Image opponentAvatarImage;
    [SerializeField] private TMP_Text opponentNicknameText;
    [SerializeField] private TMP_Text opponentChipsText;
    
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text scoreText;
    
    [Header("결과 애니메이션 설정")]
    [SerializeField] private float chipCountDuration = 1.0f;
    [SerializeField] private float chipScalePunchAmount = 0.15f;
    [SerializeField] private float chipScalePunchDuration = 0.3f;
    [SerializeField] private float chipShakeStrength = 8f;
    [SerializeField] private Color winColor = new Color(0.2f, 1f, 0.2f);
    [SerializeField] private Color loseColor = new Color(1f, 0.3f, 0.3f);

    [Header("중앙 영역 (Table)")]
    [SerializeField] private CardView[] opponentPlayedCards;
    [SerializeField] private TMP_Text potText;
    [SerializeField] private TMP_Text notificationText;
    
    [Header("족보 표시 (상단: 상대, 하단: 나)")]
    [SerializeField] private TMP_Text opponentHandRankText;
    [SerializeField] private TMP_Text handRankText;

    [Header("하단 영역 (My Play)")]
    [SerializeField] private CardView[] mySelectedCards;
    [SerializeField] private CardView[] myDeckCards;
    [SerializeField] private Button swapButton;
    [SerializeField] private Button playButton;
    [SerializeField] private TMP_Text swapCountText;

    [Header("베팅 UI")]
    [SerializeField] private GameObject bettingPanel;
    [SerializeField] private Button bet200Button;
    [SerializeField] private Button bet250Button;
    [SerializeField] private Button bet300Button;
    [SerializeField] private TMP_Text bettingStatusText;

    [Header("매치 결과 (2선승 달성 시)")]
    [SerializeField] private GameObject ScreenDim;
    [SerializeField] private GameObject winResultObject;
    [SerializeField] private GameObject loseResultObject;

    private List<Card> fullDeck = new List<Card>();
    private List<Card> myHandCards = new List<Card>();
    
    private Card?[] deckSlotData = new Card?[8]; 
    private Card?[] selectedSlotData = new Card?[5];

    private int currentSwapCount;
    private const int MaxSwapCount = 3;
    private const int MaxDeckSize = 8;
    private const int MaxSelectSize = 5;
    
    private CardPlayPhase currentPhase = CardPlayPhase.Selecting;
    private Card[] myPlayedCards;
    private bool isProcessing;
    
    private int myBetAmount;
    private int opponentBetAmount;
    private bool hasBet;
    private bool opponentHasBet;
    private Card[] opponentPlayedCardsData;
    
    private const int MaxRounds = 3;
    private const int WinsNeeded = 2;
    private int currentRound = 1;
    private int myScore = 0;
    private int opponentScore = 0;
    
    private const int StartingChips = 1000;
    private int myChips;
    private int opponentChips;
    
    private int displayedMyChips;
    private int displayedOppChips;
    private Tweener myChipCountTweener;
    private Tweener oppChipCountTweener;
    private Color chipNormalColor = Color.white;

    void OnEnable()
    {
        GameEvents.OnGameStart += OnGameStart;
        GameEvents.OnRoundStart += OnRoundStart;
        GameEvents.OnCardsDealt += OnCardsDealt;
        GameEvents.OnScoreUpdate += OnScoreUpdate;
        GameEvents.OnChipsChanged += OnChipsChanged;
        GameEvents.OnPotUpdate += OnPotUpdate;
        GameEvents.OnOpponentCardSubmitted += OnOpponentCardSubmitted;
        GameEvents.OnBothPlayersReady += OnBothPlayersReady;
        GameEvents.OnBetsRevealed += OnBetsRevealed;

        if (swapButton != null) swapButton.onClick.AddListener(OnSwapClicked);
        if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
        
        if (bet200Button != null) bet200Button.onClick.AddListener(() => OnBetSelected(200));
        if (bet250Button != null) bet250Button.onClick.AddListener(() => OnBetSelected(250));
        if (bet300Button != null) bet300Button.onClick.AddListener(() => OnBetSelected(300));

        foreach (var cv in myDeckCards)
            if (cv != null) cv.OnCardClicked += OnDeckCardClicked;

        foreach (var cv in mySelectedCards)
            if (cv != null) cv.OnCardClicked += OnSelectedCardClicked;
    }

    void OnDisable()
    {
        GameEvents.OnGameStart -= OnGameStart;
        GameEvents.OnRoundStart -= OnRoundStart;
        GameEvents.OnCardsDealt -= OnCardsDealt;
        GameEvents.OnScoreUpdate -= OnScoreUpdate;
        GameEvents.OnChipsChanged -= OnChipsChanged;
        GameEvents.OnPotUpdate -= OnPotUpdate;
        GameEvents.OnOpponentCardSubmitted -= OnOpponentCardSubmitted;
        GameEvents.OnBothPlayersReady -= OnBothPlayersReady;
        GameEvents.OnBetsRevealed -= OnBetsRevealed;

        if (swapButton != null) swapButton.onClick.RemoveListener(OnSwapClicked);
        if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
        
        if (bet200Button != null) bet200Button.onClick.RemoveAllListeners();
        if (bet250Button != null) bet250Button.onClick.RemoveAllListeners();
        if (bet300Button != null) bet300Button.onClick.RemoveAllListeners();

        foreach (var cv in myDeckCards)
            if (cv != null) cv.OnCardClicked -= OnDeckCardClicked;

        foreach (var cv in mySelectedCards)
            if (cv != null) cv.OnCardClicked -= OnSelectedCardClicked;
        
        if (myChipCountTweener != null && myChipCountTweener.IsActive())
            myChipCountTweener.Kill();
        if (oppChipCountTweener != null && oppChipCountTweener.IsActive())
            oppChipCountTweener.Kill();
    }
    
    void OnOpponentCardSubmitted(int cardCount)
    {
        if (currentPhase == CardPlayPhase.Showdown || currentPhase == CardPlayPhase.RoundEnd)
        {
            return;
        }
        
        int displayCount = Mathf.Min(cardCount, opponentPlayedCards.Length);
        for (int i = 0; i < displayCount; i++)
        {
            if (opponentPlayedCards[i] != null)
            {
                opponentPlayedCards[i].gameObject.SetActive(true);
                opponentPlayedCards[i].SetBackFace(updateSelectionVisual: false);
            }
        }
        
        for (int i = displayCount; i < opponentPlayedCards.Length; i++)
        {
            if (opponentPlayedCards[i] != null)
            {
                opponentPlayedCards[i].gameObject.SetActive(false);
            }
        }
    }
    
    void OnBothPlayersReady(Card[] opponentCards)
    {
        if (currentPhase == CardPlayPhase.Showdown || currentPhase == CardPlayPhase.RoundEnd)
        {
            return;
        }
        
        opponentPlayedCardsData = opponentCards;
        
        int cardCount = Mathf.Min(opponentCards.Length, opponentPlayedCards.Length);
        for (int i = 0; i < cardCount; i++)
        {
            if (opponentPlayedCards[i] != null)
            {
                opponentPlayedCards[i].gameObject.SetActive(true);
                opponentPlayedCards[i].SetBackFace(updateSelectionVisual: false);
            }
        }
        
        for (int i = cardCount; i < opponentPlayedCards.Length; i++)
        {
            if (opponentPlayedCards[i] != null)
            {
                opponentPlayedCards[i].gameObject.SetActive(false);
            }
        }
        
        if (currentPhase == CardPlayPhase.Selecting)
        {
            return;
        }
        
        if (currentPhase == CardPlayPhase.Betting || currentPhase == CardPlayPhase.WaitingBet)
        {
            if (hasBet && opponentHasBet)
            {
                OnShowdownStart(opponentCards);
            }
            return;
        }
    }

    protected override void OnShow()
    {
        var gm = GameManager.Instance;
        SetupProfiles(gm);

        InitializeNewGame();
    }

    void InitializeNewGame()
    {
        currentRound = 1;
        myScore = 0;
        opponentScore = 0;
        
        myChips = StartingChips;
        opponentChips = StartingChips;
        
        UpdateRoundScoreUI();
        UpdateChipsUI();
        UpdatePotDisplay(0);
        
        HideMatchResult();
        
        InitializeRound();
    }

    void InitializeRound()
    {
        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.ResetRoundState();
        }
        
        fullDeck = PokerHandEvaluator.CreateFullDeck();
        PokerHandEvaluator.ShuffleDeck(fullDeck);
        
        myHandCards.Clear();
        
        for (int i = 0; i < deckSlotData.Length; i++) deckSlotData[i] = null;
        for (int i = 0; i < selectedSlotData.Length; i++) selectedSlotData[i] = null;
        
        DrawCardsToHand(8);

        currentSwapCount = MaxSwapCount;
        currentPhase = CardPlayPhase.Selecting;
        isProcessing = false;
        myPlayedCards = null;
        
        myBetAmount = 0;
        opponentBetAmount = 0;
        hasBet = false;
        opponentHasBet = false;
        opponentPlayedCardsData = null;
        
        foreach (var card in opponentPlayedCards)
        {
            if (card != null)
            {
                card.gameObject.SetActive(false);
            }
        }
        
        HideBettingUI();
        
        UpdatePotDisplay(0);
        
        if (handRankText != null) handRankText.text = "";
        if (opponentHandRankText != null) opponentHandRankText.text = "";
        
        UpdateUIState();
        UpdateNotification(string.Empty);
    }
    
    void UpdateRoundScoreUI()
    {
        if (roundText != null)
            roundText.text = $"Round {currentRound}/{MaxRounds}";
        
        if (scoreText != null)
            scoreText.text = $"{myScore} - {opponentScore}";
    }
    
    void UpdateChipsUI()
    {
        displayedMyChips = myChips;
        displayedOppChips = opponentChips;
        
        if (myChipsText != null)
            myChipsText.text = myChips.ToString("N0");
        
        if (opponentChipsText != null)
            opponentChipsText.text = opponentChips.ToString("N0");
    }
    
    void AnimateChipsChange(int prevMyChips, int prevOppChips)
    {
        int myDiff = myChips - prevMyChips;
        int oppDiff = opponentChips - prevOppChips;
        
        if (myDiff != 0 && myChipsText != null)
        {
            AnimateChipText(myChipsText, prevMyChips, myChips, myDiff > 0, isMyChip: true);
        }
        
        if (oppDiff != 0 && opponentChipsText != null)
        {
            AnimateChipText(opponentChipsText, prevOppChips, opponentChips, oppDiff > 0, isMyChip: false);
        }
    }
    
    void AnimateChipText(TMP_Text chipText, int fromValue, int toValue, bool isGain, bool isMyChip)
    {
        if (isMyChip)
        {
            if (myChipCountTweener != null && myChipCountTweener.IsActive())
                myChipCountTweener.Kill();
        }
        else
        {
            if (oppChipCountTweener != null && oppChipCountTweener.IsActive())
                oppChipCountTweener.Kill();
        }
        
        Transform textTransform = chipText.transform;
        Vector3 originalScale = textTransform.localScale;
        Vector3 originalPos = textTransform.localPosition;
        
        Color flashColor = isGain ? winColor : loseColor;
        chipText.color = flashColor;
        
        int currentVal = fromValue;
        var tweener = DOTween.To(
            () => currentVal,
            value =>
            {
                currentVal = value;
                if (isMyChip)
                    displayedMyChips = value;
                else
                    displayedOppChips = value;
                chipText.text = value.ToString("N0");
            },
            toValue,
            chipCountDuration
        )
        .SetEase(Ease.OutQuad)
        .OnComplete(() =>
        {
            chipText.DOColor(chipNormalColor, 0.3f);
        })
        .OnKill(() =>
        {
            if (isMyChip)
                myChipCountTweener = null;
            else
                oppChipCountTweener = null;
        });
        
        if (isMyChip)
            myChipCountTweener = tweener;
        else
            oppChipCountTweener = tweener;
        
        textTransform.DOPunchScale(Vector3.one * chipScalePunchAmount, chipScalePunchDuration, vibrato: 1, elasticity: 0.5f)
            .OnComplete(() => textTransform.localScale = originalScale);
        
        if (!isGain)
        {
            textTransform.DOShakePosition(chipScalePunchDuration, chipShakeStrength, vibrato: 10, fadeOut: true)
                .OnComplete(() => textTransform.localPosition = originalPos);
        }
    }

    void SetupProfiles(GameManager gm)
    {
        var spriteManager = SpriteManager.Instance;
        
        if (gm != null && gm.CurrentState.MyProfile != null)
        {
            var myProfile = gm.CurrentState.MyProfile;
            
            if (myNicknameText != null) 
                myNicknameText.text = myProfile.Nickname;
            
            if (myChipsText != null) 
                myChipsText.text = myProfile.Chips.ToString("N0");
            
            if (myAvatarImage != null && spriteManager != null)
            {
                myAvatarImage.sprite = spriteManager.GetAvatarSprite(myProfile.AvatarIndex);
            }
        }

        if (gm != null && gm.CurrentMatch?.OpponentPlayer != null)
        {
            var opp = gm.CurrentMatch.OpponentPlayer;
            
            if (opponentNicknameText != null) 
                opponentNicknameText.text = opp.Nickname;
            
            if (opponentChipsText != null) 
                opponentChipsText.text = opp.Chips.ToString("N0");
            
            if (opponentAvatarImage != null && spriteManager != null)
            {
                opponentAvatarImage.sprite = spriteManager.GetAvatarSprite(opp.AvatarIndex);
            }
        }
    }

    void DrawCardsToHand(int count)
    {
        if (count > 0)
        {
            AudioManager.Instance?.PlayCardDeal();
        }
        
        for (int i = 0; i < count; i++)
        {
            if (fullDeck.Count == 0) break;

            Card newCard = fullDeck[0];
            fullDeck.RemoveAt(0);

            int emptyIdx = -1;
            for (int j = 0; j < MaxDeckSize; j++)
            {
                if (deckSlotData[j] == null)
                {
                    emptyIdx = j;
                    break;
                }
            }

            if (emptyIdx != -1)
            {
                deckSlotData[emptyIdx] = newCard;
            }
        }
        
        SortDeckSlotData();
    }
    
    void SortDeckSlotData()
    {
        var sortedCards = deckSlotData
            .Where(c => c.HasValue)
            .Select(c => c.Value)
            .OrderByDescending(c => (int)c.Rank)
            .ThenBy(c => (int)c.Suit)
            .ToList();
        
        for (int i = 0; i < deckSlotData.Length; i++)
        {
            deckSlotData[i] = i < sortedCards.Count ? sortedCards[i] : (Card?)null;
        }
    }

    void UpdateUIState()
    {
        for (int i = 0; i < MaxDeckSize; i++)
        {
            if (i >= myDeckCards.Length) break;
            
            if (deckSlotData[i].HasValue)
            {
                myDeckCards[i].gameObject.SetActive(true);
                myDeckCards[i].SetCard(deckSlotData[i].Value, animate: false, updateSelectionVisual: false);
                myDeckCards[i].SetSelected(false, false);
            }
            else
            {
                myDeckCards[i].gameObject.SetActive(false);
                myDeckCards[i].SetSelected(false, false);
            }
        }

        int selectedCount = 0;
        for (int i = 0; i < MaxSelectSize; i++)
        {
            if (i >= mySelectedCards.Length) break;

            if (selectedSlotData[i].HasValue)
            {
                mySelectedCards[i].gameObject.SetActive(true);
                mySelectedCards[i].SetCard(selectedSlotData[i].Value, animate: false, updateSelectionVisual: false);
                mySelectedCards[i].SetSelected(false, false);
                selectedCount++;
            }
            else
            {
                mySelectedCards[i].gameObject.SetActive(false);
                mySelectedCards[i].SetSelected(false, false);
            }
        }

        bool isSelectingPhase = currentPhase == CardPlayPhase.Selecting && !isProcessing;
        
        if (swapButton != null)
        {
            bool canSwap = isSelectingPhase && selectedCount > 0 && selectedCount <= 5 && currentSwapCount > 0;
            swapButton.interactable = canSwap;
            
            var btnText = swapButton.GetComponentInChildren<TMP_Text>();
            if (btnText != null) btnText.text = $"SWAP ({currentSwapCount}/{MaxSwapCount})";
        }

        if (playButton != null)
        {
            bool canPlay = isSelectingPhase && selectedCount >= 1; 
            playButton.interactable = canPlay;
        }

        if (currentPhase == CardPlayPhase.Selecting)
        {
            if (selectedCount >= 1 && handRankText != null)
            {
                var cards = selectedSlotData.Where(c => c.HasValue).Select(c => c.Value).ToArray();
                var eval = PokerHandEvaluator.Evaluate(cards);
                handRankText.text = PokerHandEvaluator.GetHandRankName(eval.Rank);
            }
            else if (handRankText != null)
            {
                handRankText.text = "";
            }
        }
        
        Canvas.ForceUpdateCanvases();
    }

    void OnDeckCardClicked(CardView clickedCard)
    {
        if (currentPhase != CardPlayPhase.Selecting || isProcessing) return;
        
        int deckIdx = System.Array.IndexOf(myDeckCards, clickedCard);
        if (deckIdx == -1 || deckSlotData[deckIdx] == null) return;

        int emptySelectIdx = -1;
        for (int i = 0; i < MaxSelectSize; i++)
        {
            if (selectedSlotData[i] == null)
            {
                emptySelectIdx = i;
                break;
            }
        }

        if (emptySelectIdx != -1)
        {
            AudioManager.Instance?.PlayCardSelect();
            MoveCardToSelectedSlotAsync(clickedCard, deckIdx, emptySelectIdx).Forget();
        }
        else
        {
            UpdateNotification("선택 슬롯이 가득 찼습니다.");
        }
    }
    
    private async UniTask MoveCardToSelectedSlotAsync(CardView cardView, int deckIdx, int selectIdx)
    {
        cardView.SetSelected(true);
        
        await UniTask.Delay(200);
        
        selectedSlotData[selectIdx] = deckSlotData[deckIdx];
        deckSlotData[deckIdx] = null;
        
        UpdateUIState();
    }

    void OnSelectedCardClicked(CardView clickedCard)
    {
        if (currentPhase != CardPlayPhase.Selecting || isProcessing) return;
        
        int selectIdx = System.Array.IndexOf(mySelectedCards, clickedCard);
        if (selectIdx == -1 || selectedSlotData[selectIdx] == null) return;

        int emptyDeckIdx = -1;
        for (int i = 0; i < MaxDeckSize; i++)
        {
            if (deckSlotData[i] == null)
            {
                emptyDeckIdx = i;
                break;
            }
        }

        if (emptyDeckIdx != -1)
        {
            AudioManager.Instance?.PlayCardSelect();
            MoveCardToDeckSlotAsync(clickedCard, selectIdx, emptyDeckIdx).Forget();
        }
    }
    
    private async UniTask MoveCardToDeckSlotAsync(CardView cardView, int selectIdx, int deckIdx)
    {
        cardView.SetSelected(true);
        await UniTask.Delay(100);
        cardView.SetSelected(false);
        
        await UniTask.Delay(150);
        
        deckSlotData[deckIdx] = selectedSlotData[selectIdx];
        selectedSlotData[selectIdx] = null;
        
        SortDeckSlotData();
        
        UpdateUIState();
    }

    void OnSwapClicked()
    {
        if (currentPhase != CardPlayPhase.Selecting || isProcessing) return;
        if (currentSwapCount <= 0) return;

        int discardCount = 0;
        for (int i = 0; i < MaxSelectSize; i++)
        {
            if (selectedSlotData[i].HasValue)
            {
                if (mySelectedCards[i] != null)
                {
                    mySelectedCards[i].SetSelected(false, false);
                }
                selectedSlotData[i] = null;
                discardCount++;
            }
        }

        if (discardCount > 0)
        {
            DrawCardsToHand(discardCount);
            
            currentSwapCount--;
            UpdateUIState();
            UpdateNotification($"{discardCount}장 교환했습니다.");
        }
    }

    void OnPlayClicked()
    {
        if (currentPhase != CardPlayPhase.Selecting || isProcessing) return;
        
        var playedCards = selectedSlotData.Where(c => c.HasValue).Select(c => c.Value).ToArray();
        
        if (playedCards.Length == 0) 
        {
            UpdateNotification("최소 1장 이상 선택해야 합니다.");
            return;
        }

        isProcessing = true;
        
        myPlayedCards = playedCards;
        
        if (playedCards.Length == 5)
        {
            var myEvaluation = PokerHandEvaluator.Evaluate(playedCards);
            string handRankName = PokerHandEvaluator.GetHandRankName(myEvaluation.Rank);
            
            if (handRankText != null)
            {
                handRankText.text = handRankName;
            }
        }
        else
        {
            if (handRankText != null)
            {
                handRankText.text = "";
            }
        }
        
        if (playButton != null) playButton.interactable = false;
        if (swapButton != null) swapButton.interactable = false;
        
        currentPhase = CardPlayPhase.Betting;
        
        UpdateNotification("");
        
        ShowBettingUI();
        
        UpdateUIState();
        
        isProcessing = false;
        
        if (NetworkManager.Instance != null && NetworkManager.Instance.IsConnected)
        {
            if (NetworkManager.Instance.IsServerMode)
            {
                NetworkManager.Instance.HostSubmitCards(playedCards);
            }
            else
            {
                var packet = PacketSerializer.CreateSubmitCardsPacket(playedCards);
                NetworkManager.Instance.SendPacket(packet);
            }
        }
    }
    
    
    void ShowBettingUI()
    {
        if (bettingPanel != null)
        {
            bettingPanel.SetActive(true);
        }
        
        SetBettingButtonsInteractable(true);
        
        if (bettingStatusText != null && myPlayedCards != null && myPlayedCards.Length == 5)
        {
            var eval = PokerHandEvaluator.Evaluate(myPlayedCards);
            string rankName = PokerHandEvaluator.GetHandRankName(eval.Rank);
            bettingStatusText.text = rankName;
            bettingStatusText.color = Color.white;
        }
        else if (bettingStatusText != null)
        {
            bettingStatusText.text = "";
        }
        
        AudioManager.Instance?.PlayClick();
    }
    
    void HideBettingUI()
    {
        if (bettingPanel != null)
        {
            bettingPanel.SetActive(false);
        }
    }
    
    void SetBettingButtonsInteractable(bool interactable)
    {
        if (bet200Button != null) bet200Button.interactable = interactable;
        if (bet250Button != null) bet250Button.interactable = interactable;
        if (bet300Button != null) bet300Button.interactable = interactable;
    }
    
    void OnBetSelected(int amount)
    {
        if (currentPhase != CardPlayPhase.Betting || hasBet) return;
        
        hasBet = true;
        myBetAmount = amount;
        
        SetBettingButtonsInteractable(false);
        
        AudioManager.Instance?.PlayChipBet();
        
        UpdatePotDisplay(myBetAmount);
        
        if (NetworkManager.Instance != null && NetworkManager.Instance.IsConnected)
        {
            NetworkManager.Instance.SelectBet(BettingLogic.ToBetAmount(amount));
        }
        
        if (opponentHasBet)
        {
            UpdateNotification("쇼다운!");
            ProcessShowdownWithBets();
        }
        else
        {
            currentPhase = CardPlayPhase.WaitingBet;
            UpdateNotification("상대 베팅 대기 중...");
            
            if (bettingStatusText != null)
            {
                bettingStatusText.text = "상대 베팅 대기 중...";
                bettingStatusText.color = new Color(1f, 1f, 0.5f);
            }
            
            if (NetworkManager.Instance == null || !NetworkManager.Instance.IsConnected)
            {
                SimulateOpponentBetAsync().Forget();
            }
        }
    }
    
    void OnBetsRevealed(int myBet, int oppBet)
    {
        if (currentPhase == CardPlayPhase.Showdown || currentPhase == CardPlayPhase.RoundEnd)
        {
            return;
        }
        
        if (currentPhase == CardPlayPhase.Selecting)
        {
            return;
        }
        
        opponentBetAmount = oppBet;
        opponentHasBet = true;
        
        int totalPot = myBet + oppBet;
        UpdatePotDisplay(totalPot);
        
        if (hasBet)
        {
            ProcessShowdownWithBets();
        }
    }
    
    void ProcessShowdownWithBets()
    {
        HideBettingUI();
        
        if (opponentPlayedCardsData != null)
        {
            OnShowdownStart(opponentPlayedCardsData);
        }
        else
        {
            if (NetworkManager.Instance == null || !NetworkManager.Instance.IsConnected)
            {
                SimulateOpponentPlayAsync().Forget();
            }
            else
            {
                UpdateNotification("상대 카드 대기 중...");
            }
        }
    }
    
    private async UniTask SimulateOpponentBetAsync()
    {
        await UniTask.Delay(1500);
        
        int[] betOptions = { 200, 250, 300 };
        int randomBet = betOptions[UnityEngine.Random.Range(0, betOptions.Length)];
        
        opponentBetAmount = randomBet;
        opponentHasBet = true;
        
        int totalPot = myBetAmount + opponentBetAmount;
        UpdatePotDisplay(totalPot);
        
        ProcessShowdownWithBets();
    }
    
    
    private async UniTask SimulateOpponentPlayAsync()
    {
        await UniTask.Delay(2000);
        
        var oppCards = new Card[5];
        for (int i = 0; i < 5; i++)
        {
            oppCards[i] = fullDeck[UnityEngine.Random.Range(0, fullDeck.Count)];
        }
        
        OnShowdownStart(oppCards);
    }
    
    void OnShowdownStart(Card[] opponentCards)
    {
        if (currentPhase != CardPlayPhase.Betting && 
            currentPhase != CardPlayPhase.WaitingBet &&
            currentPhase != CardPlayPhase.WaitingForOpponent && 
            currentPhase != CardPlayPhase.Selecting)
        {
            return;
        }
        
        HideBettingUI();
        
        ProcessShowdownAsync(opponentCards).Forget();
    }
    
    private async UniTask ProcessShowdownAsync(Card[] opponentCards)
    {
        currentPhase = CardPlayPhase.Showdown;
        UpdateNotification("Showdown!");
        
        if (handRankText != null) handRankText.text = "";
        if (opponentHandRankText != null) opponentHandRankText.text = "";
        
        
        int cardCount = Mathf.Min(opponentCards.Length, opponentPlayedCards.Length);
        for (int i = 0; i < cardCount; i++)
        {
            if (opponentPlayedCards[i] != null)
            {
                opponentPlayedCards[i].gameObject.SetActive(true);
                opponentPlayedCards[i].SetCard(opponentCards[i], animate: true, updateSelectionVisual: false);
                AudioManager.Instance?.PlayCardFlip();
            }
            await UniTask.Delay(200);
        }
        
        for (int i = cardCount; i < opponentPlayedCards.Length; i++)
        {
            if (opponentPlayedCards[i] != null)
                opponentPlayedCards[i].gameObject.SetActive(false);
        }
        
        await UniTask.Delay(500);
        
        int result;
        string myRankName;
        string oppRankName;
        
        var myEvaluation = PokerHandEvaluator.Evaluate(myPlayedCards);
        var oppEvaluation = PokerHandEvaluator.Evaluate(opponentCards);
        
        result = myEvaluation.CompareTo(oppEvaluation);
        myRankName = PokerHandEvaluator.GetHandRankName(myEvaluation.Rank);
        oppRankName = PokerHandEvaluator.GetHandRankName(oppEvaluation.Rank);
        
        if (handRankText != null) handRankText.text = myRankName;
        if (opponentHandRankText != null) opponentHandRankText.text = oppRankName;
        
        string resultMsg = result > 0 ? "WIN!" : (result < 0 ? "LOSE..." : string.Empty);
        
        int prevMyChips = myChips;
        int prevOppChips = opponentChips;
        
        if (result > 0)
        {
            myScore++;
            int potWinnings = myBetAmount + opponentBetAmount;
            myChips += opponentBetAmount;
            opponentChips -= opponentBetAmount;
        }
        else if (result < 0)
        {
            opponentScore++;
            myChips -= myBetAmount;
            opponentChips += myBetAmount;
        }
        
        UpdateRoundScoreUI();
        AnimateChipsChange(prevMyChips, prevOppChips);
        
        UpdateNotification(resultMsg);
        
        if (result > 0)
            AudioManager.Instance?.PlayChipWin();
        else if (result < 0)
            AudioManager.Instance?.PlayChipLose();
        
        currentPhase = CardPlayPhase.RoundEnd;
        
        await UniTask.Delay(3000);
        
        if (myScore >= WinsNeeded)
        {
            ShowMatchResult(true);
            return;
        }
        else if (opponentScore >= WinsNeeded)
        {
            ShowMatchResult(false);
            return;
        }
        
        currentRound++;
        await PrepareNextRoundAsync();
    }

    async UniTask PrepareNextRoundAsync()
    {
        await UniTask.Yield();
        
        InitializeRound();
        
        UpdateRoundScoreUI();
        
        await UniTask.Yield();
    }

    void OnGameStart(MatchInfo matchInfo)
    {
        SetupProfiles(GameManager.Instance);
    }
    
    void OnRoundStart(int round) { }
    void OnCardsDealt(Card[] cards, HandEvaluation eval) { }
    void OnScoreUpdate(int my, int opp) { UpdateScoreDisplay(my, opp); }
    void OnChipsChanged(int my, int opp) 
    { 
        int prevMy = myChips;
        int prevOpp = opponentChips;
        myChips = my;
        opponentChips = opp;
        AnimateChipsChange(prevMy, prevOpp);
    }
    void OnPotUpdate(int pot) { UpdatePotDisplay(pot); }

    void UpdateScoreDisplay(int my, int opp) { if(scoreText) scoreText.text = $"{my} - {opp}"; }
    void UpdatePotDisplay(int pot) { if(potText) potText.text = pot > 0 ? $"{pot}" : "0"; }
    
    void UpdateNotification(string msg)
    {
        if (notificationText == null) return;
        
        notificationText.text = msg;
        
        if (msg.Contains("WIN"))
        {
            notificationText.color = winColor;
        }
        else if (msg.Contains("LOSE"))
        {
            notificationText.color = loseColor;
        }
        else
        {
            notificationText.color = Color.white;
        }
    }

    void ShowMatchResult(bool isVictory)
    {
        if (handRankText != null) handRankText.text = "";
        if (opponentHandRankText != null) opponentHandRankText.text = "";
        
        if (ScreenDim != null)
        {
            ScreenDim.SetActive(true);
        }
        
        if (isVictory)
        {
            if (winResultObject != null)
            {
                winResultObject.SetActive(true);
            }
            if (loseResultObject != null)
            {
                loseResultObject.SetActive(false);
            }
            AudioManager.Instance?.PlayWin();
        }
        else
        {
            if (loseResultObject != null)
            {
                loseResultObject.SetActive(true);
            }
            if (winResultObject != null)
            {
                winResultObject.SetActive(false);
            }
            AudioManager.Instance?.PlayLose();
        }
    }

    void HideMatchResult()
    {
        if (ScreenDim != null)
        {
            ScreenDim.SetActive(false);
        }
        if (winResultObject != null)
        {
            winResultObject.SetActive(false);
        }
        if (loseResultObject != null)
        {
            loseResultObject.SetActive(false);
        }
    }

    void ResetTable()
    {
        foreach (var card in myDeckCards) 
        {
            if (card != null)
            {
                card.gameObject.SetActive(false);
                card.SetBackFace();
            }
        }
        
        foreach (var card in mySelectedCards) 
        {
            if (card != null)
            {
                card.gameObject.SetActive(false);
                card.SetBackFace();
            }
        }
        
        foreach (var card in opponentPlayedCards)
        {
            if (card != null)
            {
                card.gameObject.SetActive(true);
                card.SetBackFace(updateSelectionVisual: false);
            }
        }

        if (handRankText != null) handRankText.text = "";
        if (opponentHandRankText != null) opponentHandRankText.text = "";
        if (notificationText != null) notificationText.text = "";
        
        HideMatchResult();
        
        for (int i = 0; i < deckSlotData.Length; i++) deckSlotData[i] = null;
        for (int i = 0; i < selectedSlotData.Length; i++) selectedSlotData[i] = null;
        
        currentSwapCount = MaxSwapCount;
    }

    protected override void OnHide()
    {
        ResetTable();
    }
}
