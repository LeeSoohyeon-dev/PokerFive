using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class ProfilePopupController : BasePanel
{
    [Header("입력")]
    [SerializeField] private TMP_InputField nicknameInput;

    [Header("아바타 (랜덤 배정)")]
    [SerializeField] private Image avatarImage;

    [Header("버튼")]
    [SerializeField] private Button confirmButton;

    [Header("메시지")]
    [SerializeField] private TMP_Text errorText;

    private int randomAvatarIndex;

    const int MinNicknameLength = 2;
    const int MaxNicknameLength = 12;

    private void Awake()
    {
        Initialize();
    }

    public override void Initialize()
    {
        base.Initialize();

        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirm);

        if (nicknameInput != null)
            nicknameInput.onValueChanged.AddListener(OnNicknameChanged);
    }

    protected override void OnShow()
    {
        int avatarCount = SpriteManager.Instance?.AvatarCount ?? 1;
        randomAvatarIndex = Random.Range(0, avatarCount);
        UpdateAvatarDisplay();
        
        if (nicknameInput != null)
            nicknameInput.text = "";

        ClearError();
    }

    void UpdateAvatarDisplay()
    {
        if (avatarImage != null && SpriteManager.Instance != null)
        {
            avatarImage.sprite = SpriteManager.Instance.GetAvatarSprite(randomAvatarIndex);
        }
    }

    void OnNicknameChanged(string value)
    {
        ClearError();
    }

    void OnConfirm()
    {
        AudioManager.Instance?.PlayClick();

        string nickname = nicknameInput?.text?.Trim() ?? "";

        if (nickname.Length < MinNicknameLength)
        {
            ShowError($"닉네임은 {MinNicknameLength}자 이상이어야 합니다.");
            return;
        }

        if (nickname.Length > MaxNicknameLength)
        {
            ShowError($"닉네임은 {MaxNicknameLength}자 이하여야 합니다.");
            return;
        }

        GameManager.Instance?.SetProfile(nickname, randomAvatarIndex);

        var ui = UIManager.Instance;
        if (ui == null)
        {
            GameEvents.InvokeToastMessage("UIManager가 없습니다. 씬 구성 확인 필요");
            return;
        }

        ui.HidePopup();
        GameEvents.InvokeScreenChangeRequest(GamePhase.Lobby);
    }

    void ShowError(string message)
    {
        if (errorText != null)
        {
            errorText.text = message;
            errorText.gameObject.SetActive(true);
        }
    }

    void ClearError()
    {
        if (errorText != null)
            errorText.gameObject.SetActive(false);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (confirmButton != null)
            confirmButton.onClick.RemoveListener(OnConfirm);
        if (nicknameInput != null)
            nicknameInput.onValueChanged.RemoveListener(OnNicknameChanged);
    }
}
