using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;


public class MatchResultPopupController : BasePanel
{
    [Header("결과 표시")]
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text totalChipChangeText;

    [Header("결과 이미지")]
    [SerializeField] private Image resultImage;
    [SerializeField] private Sprite victorySprite;
    [SerializeField] private Sprite defeatSprite;
    [SerializeField] private Sprite drawSprite;

    [Header("버튼")]
    [SerializeField] private Button rematchButton;
    [SerializeField] private Button lobbyButton;

    [Header("이펙트")]
    [SerializeField] private ParticleSystem confettiParticle;

    [Header("색상")]
    [SerializeField] private Color winColor = new Color(1f, 0.84f, 0f);
    [SerializeField] private Color loseColor = new Color(0.5f, 0.5f, 0.5f);

    private MatchResultInfo currentResult;

    public override void Initialize()
    {
        base.Initialize();

        if (rematchButton != null)
            rematchButton.onClick.AddListener(OnRematchClick);

        if (lobbyButton != null)
            lobbyButton.onClick.AddListener(OnLobbyClick);
    }

    void OnEnable()
    {
        GameEvents.OnGameEnd += ShowResult;
    }

    void OnDisable()
    {
        GameEvents.OnGameEnd -= ShowResult;
    }

    public void ShowResult(MatchResultInfo result)
    {
        currentResult = result;
        Show();
    }

    protected override void OnShow()
    {
        if (currentResult == null) return;

        bool isDraw = currentResult.MyFinalWins == currentResult.OpponentFinalWins;

        if (resultImage != null)
        {
            if (currentResult.IsWinner && victorySprite != null)
            {
                resultImage.sprite = victorySprite;
                resultImage.gameObject.SetActive(true);
            }
            else if (!currentResult.IsWinner && !isDraw && defeatSprite != null)
            {
                resultImage.sprite = defeatSprite;
                resultImage.gameObject.SetActive(true);
            }
            else if (isDraw && drawSprite != null)
            {
                resultImage.sprite = drawSprite;
                resultImage.gameObject.SetActive(true);
            }
            else
            {
                resultImage.gameObject.SetActive(false);
            }
        }

        if (resultTitleText != null)
        {
            if (currentResult.IsWinner)
            {
                resultTitleText.text = "🏆 승리!";
                resultTitleText.color = winColor;
            }
            else if (isDraw)
            {
                resultTitleText.text = "🤝 무승부";
                resultTitleText.color = Color.white;
            }
            else
            {
                resultTitleText.text = "😢 패배";
                resultTitleText.color = loseColor;
            }
        }

        if (finalScoreText != null)
            finalScoreText.text = currentResult.GetFinalScoreText();

        if (totalChipChangeText != null)
        {
            int change = currentResult.TotalChipChange;
            if (change > 0)
            {
                totalChipChangeText.text = $"+{change}";
                totalChipChangeText.color = winColor;
            }
            else if (change < 0)
            {
                totalChipChangeText.text = change.ToString();
                totalChipChangeText.color = loseColor;
            }
            else
            {
                totalChipChangeText.text = "0";
            }
        }

        if (currentResult.IsWinner && confettiParticle != null)
        {
            confettiParticle.Play();
        }

        if (currentResult.IsWinner)
            AudioManager.Instance?.PlayWin();
        else
            AudioManager.Instance?.PlayLose();

        if (resultImage != null && resultImage.gameObject.activeSelf)
        {
            resultImage.transform.localScale = Vector3.zero;
            resultImage.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack);
        }
        else if (resultTitleText != null)
        {
            resultTitleText.transform.localScale = Vector3.zero;
            resultTitleText.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack);
        }
    }

    void OnRematchClick()
    {
        AudioManager.Instance?.PlayClick();
        Hide();
        GameManager.Instance?.Rematch();
    }

    void OnLobbyClick()
    {
        AudioManager.Instance?.PlayClick();
        Hide();
        GameManager.Instance?.ReturnToLobby();
    }

    protected override void OnHide()
    {
        if (confettiParticle != null)
            confettiParticle.Stop();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (rematchButton != null)
            rematchButton.onClick.RemoveListener(OnRematchClick);

        if (lobbyButton != null)
            lobbyButton.onClick.RemoveListener(OnLobbyClick);
    }
}
