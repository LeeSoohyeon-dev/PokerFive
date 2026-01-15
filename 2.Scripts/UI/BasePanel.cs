using UnityEngine;
using DG.Tweening;
using Cysharp.Threading.Tasks;

public abstract class BasePanel : MonoBehaviour
{
    [SerializeField] protected float showDuration = 0.3f;
    [SerializeField] protected float hideDuration = 0.2f;
    [SerializeField] protected Ease showEase = Ease.OutBack;
    [SerializeField] protected Ease hideEase = Ease.InBack;

    protected CanvasGroup canvasGroup;
    protected RectTransform rectTransform;
    protected bool isInitialized;

    public bool IsVisible { get; protected set; }

    public virtual void Initialize()
    {
        if (isInitialized) return;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        rectTransform = GetComponent<RectTransform>();

        gameObject.SetActive(false);
        IsVisible = false;
        isInitialized = true;
    }

    public virtual void Show()
    {
        gameObject.SetActive(true);
        IsVisible = true;

        canvasGroup.alpha = 0f;
        canvasGroup.DOFade(1f, showDuration).SetEase(showEase);

        OnShow();
    }

    public virtual void Hide()
    {
        if (!gameObject.activeSelf) return;

        IsVisible = false;

        canvasGroup.DOFade(0f, hideDuration)
            .SetEase(hideEase)
            .OnComplete(() =>
            {
                gameObject.SetActive(false);
                OnHide();
            });
    }

    public virtual void HideImmediate()
    {
        IsVisible = false;
        canvasGroup.alpha = 0f;
        gameObject.SetActive(false);
        OnHide();
    }

    protected virtual void OnShow() { }
    protected virtual void OnHide() { }

    protected virtual void OnDestroy()
    {
        DOTween.Kill(canvasGroup);
    }
}
