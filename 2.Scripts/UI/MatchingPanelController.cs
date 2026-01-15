using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class MatchingPanelController : BasePanel
{
    [Header("내 프로필")]
    [SerializeField] private Image myAvatarImage;
    [SerializeField] private TMP_Text myNicknameText;

    [Header("상대 프로필")]
    [SerializeField] private Image opponentAvatarImage;
    [SerializeField] private TMP_Text opponentNicknameText;

    [Header("상태 표시")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text statusText;

    [Header("버튼")]
    [SerializeField] private Button cancelButton;

    private float matchingTimeout;

    public override void Initialize()
    {
        base.Initialize();

        if (cancelButton != null)
            cancelButton.onClick.AddListener(OnCancelClick);

        matchingTimeout = GameConfig.Instance?.MatchingTimeout ?? 30f;
    }

    void OnEnable()
    {
        GameEvents.OnMatchingTimerUpdate += UpdateTimer;
        GameEvents.OnMatchFound += OnMatchFound;
        GameEvents.OnMatchTimeout += OnMatchTimeout;
    }

    void OnDisable()
    {
        GameEvents.OnMatchingTimerUpdate -= UpdateTimer;
        GameEvents.OnMatchFound -= OnMatchFound;
        GameEvents.OnMatchTimeout -= OnMatchTimeout;
    }

    protected override void OnShow()
    {
        var gm = GameManager.Instance;
        var spriteManager = SpriteManager.Instance;
        
        if (gm?.CurrentState.MyProfile != null)
        {
            if (myNicknameText != null)
                myNicknameText.text = gm.CurrentState.MyProfile.Nickname;

            if (myAvatarImage != null && spriteManager != null)
            {
                myAvatarImage.sprite = spriteManager.GetAvatarSprite(gm.CurrentState.MyProfile.AvatarIndex);
            }
            else if (myAvatarImage != null && spriteManager != null)
            {
                myAvatarImage.sprite = spriteManager.GetUnknownAvatarSprite();
            }
        }

        ResetOpponentDisplay();

        if (statusText != null)
            statusText.text = "상대를 찾는 중...";

        UpdateTimer(matchingTimeout);
    }

    void ResetOpponentDisplay()
    {
        if (opponentNicknameText != null)
            opponentNicknameText.text = "???";

    }

    void UpdateTimer(float remaining)
    {
        if (timerText == null) return;

        int elapsed = Mathf.FloorToInt(matchingTimeout - remaining);
        int total = Mathf.FloorToInt(matchingTimeout);

        int elapsedMin = elapsed / 60;
        int elapsedSec = elapsed % 60;
        int totalMin = total / 60;
        int totalSec = total % 60;

        timerText.text = $"{elapsedMin}:{elapsedSec:D2} / {totalMin}:{totalSec:D2}";
    }

    void OnMatchFound(PlayerInfo opponent)
    {
        AudioManager.Instance?.PlayMatchSuccess();
        
        if (opponentNicknameText != null)
            opponentNicknameText.text = opponent.Nickname;

        var spriteManager = SpriteManager.Instance;
        if (opponentAvatarImage != null && spriteManager != null)
        {
            opponentAvatarImage.sprite = spriteManager.GetAvatarSprite(opponent.AvatarIndex);
        }

        if (statusText != null)
            statusText.text = "매칭 완료!";

        if (cancelButton != null)
            cancelButton.interactable = false;
    }

    void OnMatchTimeout()
    {
        if (statusText != null)
            statusText.text = "매칭 시간 초과";

        GameEvents.InvokeToastMessage("매칭에 실패했습니다.");
    }

    void OnCancelClick()
    {
        AudioManager.Instance?.PlayClick();
        GameManager.Instance?.CancelMatching();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (cancelButton != null)
            cancelButton.onClick.RemoveListener(OnCancelClick);
    }
}
