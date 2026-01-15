using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class LobbyPanelController : BasePanel
{
    [Header("버튼")]
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button wheelButton;

    [Header("프로필 표시")]
    [SerializeField] private TMP_Text nicknameText;
    [SerializeField] private Image avatarImage;

    [Header("코인 표시")]
    [SerializeField] private TMP_Text coinText;

    public override void Initialize()
    {
        base.Initialize();

        if (startGameButton != null)
            startGameButton.onClick.AddListener(OnStartGameButtonClick);

        if (shopButton != null)
            shopButton.onClick.AddListener(OnShopButtonClick);

        if (wheelButton != null)
            wheelButton.onClick.AddListener(OnWheelButtonClick);
    }

    protected override void OnShow()
    {
        RefreshUI();
    }

    void RefreshUI()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (nicknameText != null)
            nicknameText.text = gm.CurrentState.MyProfile?.Nickname ?? "Player";

        if (avatarImage != null && SpriteManager.Instance != null)
        {
            int idx = gm.CurrentState.MyProfile?.AvatarIndex ?? 0;
            avatarImage.sprite = SpriteManager.Instance.GetAvatarSprite(idx);
        }

        if (coinText != null)
            coinText.text = gm.CurrentState.MyCoins.ToString("N0");
    }

    void OnStartGameButtonClick()
    {
        AudioManager.Instance?.PlayClick();

        var gm = GameManager.Instance;
        if (gm == null)
        {
            Debug.LogError("[Lobby] GameManager.Instance가 null입니다!");
            return;
        }

        if (GameConfig.Instance == null)
        {
            Debug.LogError("[Lobby] GameConfig.Instance가 null입니다!");
            return;
        }
        
        if (gm.CurrentState.MyCoins < GameConfig.Instance.MatchEntryCost)
        {
            GameEvents.InvokeToastMessage("코인이 부족합니다!");
            return;
        }

        gm.StartMatching();
    }

    void OnShopButtonClick()
    {
        AudioManager.Instance?.PlayClick();
        GameEvents.InvokeToastMessage("상점 준비 중");
    }

    void OnWheelButtonClick()
    {
        AudioManager.Instance?.PlayClick();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (startGameButton != null)
            startGameButton.onClick.RemoveListener(OnStartGameButtonClick);
        if (shopButton != null)
            shopButton.onClick.RemoveListener(OnShopButtonClick);
        if (wheelButton != null)
            wheelButton.onClick.RemoveListener(OnWheelButtonClick);
    }
}
