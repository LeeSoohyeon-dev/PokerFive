using UnityEngine;
using System.Collections.Generic;
using VInspector;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("패널 매핑")]
    [SerializeField] private SerializedDictionary<GamePhase, BasePanel> panelMap = new();

    [Header("팝업")]
    [SerializeField] private BasePanel profilePopup;
    [SerializeField] private BasePanel roundResultPopup;
    [SerializeField] private BasePanel matchResultPopup;

    private BasePanel currentPanel;
    private Stack<BasePanel> popupStack = new();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnEnable()
    {
        GameEvents.OnScreenChangeRequest += ShowPanel;
    }

    void OnDisable()
    {
        GameEvents.OnScreenChangeRequest -= ShowPanel;
    }

    void Start()
    {
        foreach (var panel in panelMap.Values)
        {
            if (panel != null)
                panel.Initialize();
        }

        profilePopup?.Initialize();
        roundResultPopup?.Initialize();
        matchResultPopup?.Initialize();

        if (GameManager.Instance != null && GameManager.Instance.NeedsProfileSetup())
        {
            ShowPopup(profilePopup);
        }
        else
        {
            ShowPanel(GamePhase.Lobby);
        }
    }

    public void ShowPanel(GamePhase phase)
    {
        if (!panelMap.TryGetValue(phase, out var panel) || panel == null)
        {
            return;
        }

        if (currentPanel == panel)
            return;

        currentPanel?.Hide();

        panel.Show();
        currentPanel = panel;
    }

    public void ShowPopup(BasePanel popup)
    {
        if (popup == null) return;

        popup.Show();
        popupStack.Push(popup);
    }

    public void HidePopup()
    {
        if (popupStack.Count > 0)
        {
            var popup = popupStack.Pop();
            popup.Hide();
        }
    }

    public void HideAllPopups()
    {
        while (popupStack.Count > 0)
        {
            var popup = popupStack.Pop();
            popup.Hide();
        }
    }

    public void ShowProfilePopup() => ShowPopup(profilePopup);
    public void ShowRoundResultPopup() => ShowPopup(roundResultPopup);
    public void ShowMatchResultPopup() => ShowPopup(matchResultPopup);
}
