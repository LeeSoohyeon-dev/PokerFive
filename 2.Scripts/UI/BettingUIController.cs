using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;


public class BettingUIController : MonoBehaviour
{
    [Header("베팅 선택 패널")]
    [SerializeField] private GameObject bettingPanel;
    [SerializeField] private Button bet200Button;
    [SerializeField] private Button bet250Button;
    [SerializeField] private Button bet300Button;
    [SerializeField] private TMP_Text waitingText;

    [Header("응답 선택 패널")]
    [SerializeField] private GameObject responsePanel;
    [SerializeField] private Button callButton;
    [SerializeField] private Button foldButton;
    [SerializeField] private TMP_Text callAmountText;

    [Header("애니메이션")]
    [SerializeField] private float buttonScaleAmount = 1.1f;
    [SerializeField] private float buttonAnimDuration = 0.2f;

    private bool hasSelectedBet;

    void Awake()
    {
        if (bet200Button != null)
            bet200Button.onClick.AddListener(() => OnBetSelected(BetAmount.TwoHundred));

        if (bet250Button != null)
            bet250Button.onClick.AddListener(() => OnBetSelected(BetAmount.TwoFifty));

        if (bet300Button != null)
            bet300Button.onClick.AddListener(() => OnBetSelected(BetAmount.ThreeHundred));

        if (callButton != null)
            callButton.onClick.AddListener(() => OnResponseSelected(BettingResponse.Call));

        if (foldButton != null)
            foldButton.onClick.AddListener(() => OnResponseSelected(BettingResponse.Fold));
    }

    void OnEnable()
    {
        GameEvents.OnRoundPhaseChanged += OnPhaseChanged;
        GameEvents.OnBettingTimerStart += OnBettingTimerStart;
        GameEvents.OnResponseRequired += OnResponseRequired;
        GameEvents.OnWaitingOpponentBet += OnWaitingOpponentBet;
        GameEvents.OnWaitingOpponentResponse += OnWaitingOpponentResponse;
    }

    void OnDisable()
    {
        GameEvents.OnRoundPhaseChanged -= OnPhaseChanged;
        GameEvents.OnBettingTimerStart -= OnBettingTimerStart;
        GameEvents.OnResponseRequired -= OnResponseRequired;
        GameEvents.OnWaitingOpponentBet -= OnWaitingOpponentBet;
        GameEvents.OnWaitingOpponentResponse -= OnWaitingOpponentResponse;
    }

    void OnPhaseChanged(RoundPhase phase)
    {
        switch (phase)
        {
            case RoundPhase.Betting:
                ShowBettingUI();
                break;
            case RoundPhase.WaitingBet:
                ShowWaitingUI();
                break;
            case RoundPhase.Responding:
                break;
            case RoundPhase.WaitingResponse:
                ShowWaitingResponseUI();
                break;
            default:
                HideAll();
                break;
        }
    }

    void OnBettingTimerStart(float duration)
    {
        ShowBettingUI();
    }

    void OnResponseRequired(int callAmount, float timerDuration)
    {
        ShowResponseUI(callAmount);
    }

    void OnWaitingOpponentBet()
    {
        ShowWaitingUI();
    }

    void OnWaitingOpponentResponse()
    {
        ShowWaitingResponseUI();
    }

    void ShowBettingUI()
    {
        hasSelectedBet = false;

        if (bettingPanel != null)
            bettingPanel.SetActive(true);

        if (responsePanel != null)
            responsePanel.SetActive(false);

        if (waitingText != null)
            waitingText.gameObject.SetActive(false);

        SetBetButtonsInteractable(true);
    }

    void ShowWaitingUI()
    {
        if (bettingPanel != null)
            bettingPanel.SetActive(true);

        if (responsePanel != null)
            responsePanel.SetActive(false);

        SetBetButtonsInteractable(false);

        if (waitingText != null)
        {
            waitingText.text = "상대 선택 중...";
            waitingText.gameObject.SetActive(true);
        }
    }

    void ShowResponseUI(int callAmount)
    {
        if (bettingPanel != null)
            bettingPanel.SetActive(false);

        if (responsePanel != null)
            responsePanel.SetActive(true);

        if (callAmountText != null)
            callAmountText.text = $"CALL {callAmount}";

        if (callButton != null)
            callButton.interactable = true;

        if (foldButton != null)
            foldButton.interactable = true;
    }

    void ShowWaitingResponseUI()
    {
        if (bettingPanel != null)
            bettingPanel.SetActive(true);

        if (responsePanel != null)
            responsePanel.SetActive(false);

        SetBetButtonsInteractable(false);

        if (waitingText != null)
        {
            waitingText.text = "상대 결정 중...";
            waitingText.gameObject.SetActive(true);
        }
    }

    void HideAll()
    {
        if (bettingPanel != null)
            bettingPanel.SetActive(false);

        if (responsePanel != null)
            responsePanel.SetActive(false);
    }

    void SetBetButtonsInteractable(bool interactable)
    {
        if (bet200Button != null)
            bet200Button.interactable = interactable;

        if (bet250Button != null)
            bet250Button.interactable = interactable;

        if (bet300Button != null)
            bet300Button.interactable = interactable;
    }

    void OnBetSelected(BetAmount amount)
    {
        if (hasSelectedBet) return;
        hasSelectedBet = true;

        AudioManager.Instance?.PlayChipBet();

        Button selectedButton = amount switch
        {
            BetAmount.TwoHundred => bet200Button,
            BetAmount.TwoFifty => bet250Button,
            BetAmount.ThreeHundred => bet300Button,
            _ => null
        };

        if (selectedButton != null)
        {
            selectedButton.transform
                .DOScale(buttonScaleAmount, buttonAnimDuration / 2f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    selectedButton.transform.DOScale(1f, buttonAnimDuration / 2f);
                });
        }

        GameManager.Instance?.SelectBet(amount);
    }

    void OnResponseSelected(BettingResponse response)
    {
        AudioManager.Instance?.PlayClick();

        if (callButton != null)
            callButton.interactable = false;

        if (foldButton != null)
            foldButton.interactable = false;

        GameManager.Instance?.Respond(response);

        HideAll();
    }

    void OnDestroy()
    {
        if (bet200Button != null)
            bet200Button.onClick.RemoveAllListeners();

        if (bet250Button != null)
            bet250Button.onClick.RemoveAllListeners();

        if (bet300Button != null)
            bet300Button.onClick.RemoveAllListeners();

        if (callButton != null)
            callButton.onClick.RemoveAllListeners();

        if (foldButton != null)
            foldButton.onClick.RemoveAllListeners();
    }
}
