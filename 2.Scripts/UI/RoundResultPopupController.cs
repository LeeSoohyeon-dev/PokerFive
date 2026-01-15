using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;


public class RoundResultPopupController : BasePanel
{
    [Header("결과 표시")]
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultDescText;
    [SerializeField] private TMP_Text chipChangeText;
    [SerializeField] private TMP_Text scoreText;

    [Header("버튼")]
    [SerializeField] private Button nextRoundButton;

    [Header("아이콘")]
    [SerializeField] private Image resultIcon;
    [SerializeField] private Sprite winIcon;
    [SerializeField] private Sprite loseIcon;
    [SerializeField] private Sprite drawIcon;

    [Header("색상")]
    [SerializeField] private Color winColor = new Color(0.2f, 0.8f, 0.2f);
    [SerializeField] private Color loseColor = new Color(0.8f, 0.2f, 0.2f);
    [SerializeField] private Color drawColor = new Color(0.8f, 0.8f, 0.2f);

    private RoundResultInfo currentResult;

    public override void Initialize()
    {
        base.Initialize();

        if (nextRoundButton != null)
            nextRoundButton.onClick.AddListener(OnNextRoundClick);
    }

    void OnEnable()
    {
        GameEvents.OnRoundResult += ShowResult;
    }

    void OnDisable()
    {
        GameEvents.OnRoundResult -= ShowResult;
    }

    public void ShowResult(RoundResultInfo result)
    {
        currentResult = result;
        Show();
    }

    protected override void OnShow()
    {
        if (currentResult == null) return;

        switch (currentResult.Result)
        {
            case RoundResult.Win:
                SetWinDisplay();
                break;
            case RoundResult.Lose:
                SetLoseDisplay();
                break;
            case RoundResult.Draw:
                SetDrawDisplay();
                break;
        }

        if (resultDescText != null && currentResult.MyHand.Rank != 0)
        {
            string myHand = PokerHandEvaluator.GetHandDescription(currentResult.MyHand);
            string oppHand = PokerHandEvaluator.GetHandDescription(currentResult.OpponentHand);

            string symbol = currentResult.Result switch
            {
                RoundResult.Win => ">",
                RoundResult.Lose => "<",
                _ => "="
            };

            resultDescText.text = $"{myHand} {symbol} {oppHand}";
        }

        if (chipChangeText != null)
        {
            int change = currentResult.ChipChange;
            if (change > 0)
            {
                chipChangeText.text = $"+{change}";
                chipChangeText.color = winColor;
            }
            else if (change < 0)
            {
                chipChangeText.text = change.ToString();
                chipChangeText.color = loseColor;
            }
            else
            {
                chipChangeText.text = "0";
                chipChangeText.color = drawColor;
            }
        }

        if (scoreText != null)
            scoreText.text = $"{currentResult.MyTotalWins} - {currentResult.OpponentTotalWins}";

        switch (currentResult.Result)
        {
            case RoundResult.Win:
                AudioManager.Instance?.PlayChipWin();
                break;
            case RoundResult.Lose:
                AudioManager.Instance?.PlayChipLose();
                break;
        }
    }

    void SetWinDisplay()
    {
        if (resultTitleText != null)
        {
            resultTitleText.text = "승리!";
            resultTitleText.color = winColor;
        }

        if (resultIcon != null && winIcon != null)
            resultIcon.sprite = winIcon;
    }

    void SetLoseDisplay()
    {
        if (resultTitleText != null)
        {
            resultTitleText.text = "패배";
            resultTitleText.color = loseColor;
        }

        if (resultIcon != null && loseIcon != null)
            resultIcon.sprite = loseIcon;
    }

    void SetDrawDisplay()
    {
        if (resultTitleText != null)
        {
            resultTitleText.text = "무승부";
            resultTitleText.color = drawColor;
        }

        if (resultIcon != null && drawIcon != null)
            resultIcon.sprite = drawIcon;
    }

    void OnNextRoundClick()
    {
        AudioManager.Instance?.PlayClick();
        Hide();

        var gm = GameManager.Instance;
        if (gm?.CurrentMatch != null && gm.CurrentMatch.IsMatchOver)
        {
            UIManager.Instance?.ShowMatchResultPopup();
        }
        else
        {
            gm?.StartNextRound();
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (nextRoundButton != null)
            nextRoundButton.onClick.RemoveListener(OnNextRoundClick);
    }
}
