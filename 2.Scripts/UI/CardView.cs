using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using Cysharp.Threading.Tasks;
using System;


public class CardView : MonoBehaviour, IPointerClickHandler
{
    [Header("이미지")]
    [SerializeField] private Image cardImage;
    [SerializeField] private Image glowImage;


    [Header("빛남 색상")]
    [SerializeField] private Color fourOfAKindColor = new Color(1f, 0.84f, 0f);
    [SerializeField] private Color straightFlushColor = new Color(0f, 0.75f, 1f);
    [SerializeField] private Color royalFlushColor = new Color(1f, 0f, 1f);

    [Header("애니메이션")]
    [SerializeField] private float flipDuration = 0.4f;
    [SerializeField] private float glowPulseDuration = 1f;
    [SerializeField] private float selectMoveY = 40f;

    private Card currentCard;
    private bool isFaceUp;
    private bool isGlowing;
    private bool isSelected;
    private Tween glowTween;
    private float originalY;
    private RectTransform rectTransform;

    public event Action<CardView> OnCardClicked;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null) originalY = rectTransform.anchoredPosition.y;

        if (glowImage != null)
            glowImage.gameObject.SetActive(false);
    }

    public void SetCard(Card card, bool animate = false, bool updateSelectionVisual = true)
    {
        currentCard = card;
        
        if (updateSelectionVisual)
        {
            isSelected = false;
            UpdateSelectionVisual(false);
        }

        if (!animate)
        {
            ResetCardTransform();
        }

        if (animate && !isFaceUp)
        {
            FlipToFrontAsync().Forget();
        }
        else
        {
            ShowFront();
        }
    }

    public void SetBackFace(bool updateSelectionVisual = true)
    {
        isFaceUp = false;
        isSelected = false;
        
        ResetCardTransform();
        
        if (updateSelectionVisual)
        {
            UpdateSelectionVisual(false);
        }

        if (cardImage != null)
        {
            if (SpriteManager.Instance != null)
                cardImage.sprite = SpriteManager.Instance.GetBackSprite();
        }

        StopGlow();
    }

    void ShowFront()
    {
        isFaceUp = true;

        if (cardImage != null)
        {
            if (SpriteManager.Instance != null)
                cardImage.sprite = SpriteManager.Instance.GetCardSprite(currentCard.CardId);
        }
    }

    void ResetCardTransform()
    {
        if (cardImage != null)
        {
            DOTween.Kill(cardImage.rectTransform);
            cardImage.rectTransform.localRotation = Quaternion.identity;
        }
        
        if (rectTransform != null)
        {
            rectTransform.localRotation = Quaternion.identity;
        }
    }

    public void ToggleSelection()
    {
        SetSelected(!isSelected);
    }

    public void SetSelected(bool selected, bool animate = true)
    {
        if (isSelected == selected) return;

        isSelected = selected;
        UpdateSelectionVisual(animate);
    }

    void UpdateSelectionVisual(bool animate)
    {
        if (rectTransform == null) return;

        float targetY = isSelected ? originalY + selectMoveY : originalY;
        
        if (animate)
        {
            rectTransform.DOAnchorPosY(targetY, 0.2f).SetEase(Ease.OutQuad);
        }
        else
        {
            Vector2 pos = rectTransform.anchoredPosition;
            pos.y = targetY;
            rectTransform.anchoredPosition = pos;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {

        OnCardClicked?.Invoke(this);
    }

    public async UniTask FlipToFrontAsync()
    {
        if (cardImage == null) return;

        var rt = cardImage.rectTransform;
        
        rt.localRotation = Quaternion.identity;
        
        Vector2 startPos = rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero;
        float bounceHeight = 15f;

        var sequence = DOTween.Sequence();
        
        sequence.Append(rt.DOLocalRotate(new Vector3(0f, 90f, 0f), flipDuration / 2f)
            .SetEase(Ease.InQuad));
        
        if (rectTransform != null)
        {
            sequence.Join(rectTransform.DOAnchorPosY(startPos.y + bounceHeight, flipDuration / 2f)
                .SetEase(Ease.OutQuad));
        }
        
        await sequence.AsyncWaitForCompletion();

        ShowFront();

        rt.localRotation = Quaternion.Euler(0f, -90f, 0f);
        
        var sequence2 = DOTween.Sequence();
        sequence2.Append(rt.DOLocalRotate(Vector3.zero, flipDuration / 2f)
            .SetEase(Ease.OutQuad));
        
        if (rectTransform != null)
        {
            sequence2.Join(rectTransform.DOAnchorPosY(startPos.y, flipDuration / 2f)
                .SetEase(Ease.InQuad));
        }
        
        await sequence2.AsyncWaitForCompletion();
        
        rt.localRotation = Quaternion.identity;
    }

    public async UniTask FlipToBackAsync()
    {
        if (cardImage == null) return;

        var rt = cardImage.rectTransform;
        
        rt.localRotation = Quaternion.identity;
        
        Vector2 startPos = rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero;
        float bounceHeight = 15f;

        var sequence = DOTween.Sequence();
        
        sequence.Append(rt.DOLocalRotate(new Vector3(0f, 90f, 0f), flipDuration / 2f)
            .SetEase(Ease.InQuad));
        
        if (rectTransform != null)
        {
            sequence.Join(rectTransform.DOAnchorPosY(startPos.y + bounceHeight, flipDuration / 2f)
                .SetEase(Ease.OutQuad));
        }
        
        await sequence.AsyncWaitForCompletion();

        isFaceUp = false;
        if (cardImage != null && SpriteManager.Instance != null)
        {
            cardImage.sprite = SpriteManager.Instance.GetBackSprite();
        }
        StopGlow();

        rt.localRotation = Quaternion.Euler(0f, -90f, 0f);
        
        var sequence2 = DOTween.Sequence();
        sequence2.Append(rt.DOLocalRotate(Vector3.zero, flipDuration / 2f)
            .SetEase(Ease.OutQuad));
        
        if (rectTransform != null)
        {
            sequence2.Join(rectTransform.DOAnchorPosY(startPos.y, flipDuration / 2f)
                .SetEase(Ease.InQuad));
        }
        
        await sequence2.AsyncWaitForCompletion();
        
        rt.localRotation = Quaternion.identity;
    }

    public void StartGlow(HandRank rank)
    {
        if (glowImage == null) return;

        Color glowColor = rank switch
        {
            HandRank.FourOfAKind => fourOfAKindColor,
            HandRank.StraightFlush => straightFlushColor,
            HandRank.RoyalFlush => royalFlushColor,
            _ => Color.white
        };

        glowImage.color = glowColor;
        glowImage.gameObject.SetActive(true);
        isGlowing = true;

        glowTween = glowImage.DOFade(0.5f, glowPulseDuration)
            .From(1f)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
    }

    public void StopGlow()
    {
        if (glowImage == null) return;

        glowTween?.Kill();
        glowImage.gameObject.SetActive(false);
        isGlowing = false;
    }

    public async UniTask DealAnimationAsync(Vector3 fromPosition, float duration = 0.3f)
    {
        var rt = GetComponent<RectTransform>();
        if (rt == null) return;

        if (originalY == 0) originalY = rt.anchoredPosition.y;

        Vector3 targetPos = rt.anchoredPosition;

        rt.anchoredPosition = fromPosition;
        rt.localScale = Vector3.zero;

        SetBackFace();
        gameObject.SetActive(true);

        await DOTween.Sequence()
            .Append(rt.DOAnchorPos(targetPos, duration).SetEase(Ease.OutQuad))
            .Join(rt.DOScale(1f, duration).SetEase(Ease.OutBack))
            .AsyncWaitForCompletion();

        AudioManager.Instance?.PlayCardDeal();
    }

    public Card CurrentCard => currentCard;
    public bool IsFaceUp => isFaceUp;
    public bool IsGlowing => isGlowing;
    public bool IsSelected => isSelected;

    void OnDestroy()
    {
        glowTween?.Kill();
        DOTween.Kill(cardImage?.rectTransform);
        if (rectTransform != null) DOTween.Kill(rectTransform);
    }
}
