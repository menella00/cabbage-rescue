using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class MenuAndHUDController : MonoBehaviour
{
    [Header("Панели (CanvasGroup)")]
    [SerializeField] private CanvasGroup mainMenuGroup;
    [SerializeField] private CanvasGroup hudGroup;
    [SerializeField] private CanvasGroup endScreenGroup;
    [SerializeField] private float transitionDuration = 0.35f;

    [Header("Главное меню")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Text menuBestScoreText;

    [Header("HUD")]
    [SerializeField] private Slider durabilitySlider;
    [SerializeField] private Text durabilityText;
    [SerializeField] private Text playerCabbageText;
    [SerializeField] private Text playerRepairText;
    [SerializeField] private Text deliveredText;
    [SerializeField] private Text hudBestScoreText;
    [SerializeField] private Text interactionPromptText;
    [SerializeField] private Text statusToastText;

    [Header("Экран завершения")]
    [SerializeField] private Text endTitleText;
    [SerializeField] private Text endDetailsText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button backToMenuButton;

    public event Action OnPlayClicked;
    public event Action OnRestartClicked;
    public event Action OnBackToMenuClicked;

    private bool isTransitioning;
    private Tween toastTween;

    private void Awake()
    {
        if (playButton != null) playButton.onClick.AddListener(HandlePlayClick);
        if (quitButton != null) quitButton.onClick.AddListener(HandleQuitClick);
        if (restartButton != null) restartButton.onClick.AddListener(HandleRestartClick);
        if (backToMenuButton != null) backToMenuButton.onClick.AddListener(HandleMenuClick);

        HideImmediate(mainMenuGroup);
        HideImmediate(hudGroup);
        HideImmediate(endScreenGroup);

        if (interactionPromptText != null) interactionPromptText.text = string.Empty;
        if (statusToastText != null) statusToastText.text = string.Empty;
    }

    private void HandlePlayClick()
    {
        if (isTransitioning) return;
        TransitionOut(mainMenuGroup, () => OnPlayClicked?.Invoke());
    }

    private void HandleQuitClick()
    {
        if (isTransitioning) return;
        isTransitioning = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void HandleRestartClick()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        OnRestartClicked?.Invoke();
    }

    private void HandleMenuClick()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        OnBackToMenuClicked?.Invoke();
    }

    public void ShowMainMenu(int bestScore)
    {
        if (menuBestScoreText != null)
            menuBestScoreText.text = $"Рекорд: {bestScore} очков";

        HideImmediate(hudGroup);
        HideImmediate(endScreenGroup);
        TransitionIn(mainMenuGroup);
    }

    public void ShowHUD(int bestScore)
    {
        if (hudBestScoreText != null)
            hudBestScoreText.text = $"Рекорд: {bestScore}";

        HideImmediate(mainMenuGroup);
        HideImmediate(endScreenGroup);
        TransitionIn(hudGroup);
    }

    public void HideHUD(Action onComplete = null)
    {
        TransitionOut(hudGroup, onComplete);
    }

    public void ShowEndScreen(bool victory, int score, int bestScore, int delivered, int target)
    {
        HideImmediate(hudGroup);

        if (endTitleText != null)
        {
            endTitleText.text = victory ? "ПОБЕДА! КАПУСТА СПАСЕНА!" : "ПОРАЖЕНИЕ! ТЕЛЕЖКА РАЗРУШЕНА!";
            endTitleText.color = victory ? new Color(0.45f, 1f, 0.45f) : new Color(1f, 0.4f, 0.4f);
        }

        if (endDetailsText != null)
        {
            endDetailsText.text = $"Доставлено капусты: {delivered} / {target}\nСчёт за попытку: {score}\nЛучший рекорд: {bestScore}";
        }

        TransitionIn(endScreenGroup);
    }

    public void UpdateCartUI(float currentDurability, float maxDurability, int delivered, int target)
    {
        if (durabilitySlider != null)
        {
            durabilitySlider.maxValue = maxDurability;
            durabilitySlider.value = currentDurability;
        }

        if (durabilityText != null)
            durabilityText.text = $"Прочность тележки: {Mathf.CeilToInt(currentDurability)} / {Mathf.CeilToInt(maxDurability)}";

        if (deliveredText != null)
            deliveredText.text = $"Доставлено капусты: {delivered} / {target}";
    }

    public void UpdateInventoryUI(int cabbage, int repair, int used, int maxCap)
    {
        if (playerCabbageText != null)
            playerCabbageText.text = $"Капуста у игрока: {cabbage} (инвентарь {used}/{maxCap})";

        if (playerRepairText != null)
            playerRepairText.text = $"Ремонтные материалы: {repair}";
    }

    public void UpdatePrompt(string prompt)
    {
        if (interactionPromptText != null)
            interactionPromptText.text = prompt;
    }

    public void ShowStatusToast(string message)
    {
        if (statusToastText == null) return;

        toastTween?.Kill();
        statusToastText.text = message;
        Color c = statusToastText.color;
        c.a = 1f;
        statusToastText.color = c;

        toastTween = statusToastText.DOFade(0f, 0.6f).SetDelay(2f).SetUpdate(true);
    }

    private void TransitionIn(CanvasGroup group, Action onComplete = null)
    {
        if (group == null)
        {
            onComplete?.Invoke();
            return;
        }

        isTransitioning = true;
        group.DOKill();
        group.transform.DOKill();

        group.gameObject.SetActive(true);
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = true;
        group.transform.localScale = Vector3.one * 0.94f;

        Sequence seq = DOTween.Sequence().SetUpdate(true);
        seq.Join(group.DOFade(1f, transitionDuration));
        seq.Join(group.transform.DOScale(1f, transitionDuration).SetEase(Ease.OutBack));
        seq.OnComplete(() =>
        {
            group.interactable = true;
            isTransitioning = false;
            onComplete?.Invoke();
        });
    }

    private void TransitionOut(CanvasGroup group, Action onComplete = null)
    {
        if (group == null || !group.gameObject.activeSelf)
        {
            onComplete?.Invoke();
            return;
        }

        isTransitioning = true;
        group.DOKill();
        group.transform.DOKill();

        group.interactable = false;

        Sequence seq = DOTween.Sequence().SetUpdate(true);
        seq.Join(group.DOFade(0f, transitionDuration));
        seq.Join(group.transform.DOScale(0.94f, transitionDuration).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            group.blocksRaycasts = false;
            group.gameObject.SetActive(false);
            isTransitioning = false;
            onComplete?.Invoke();
        });
    }

    private void HideImmediate(CanvasGroup group)
    {
        if (group == null) return;
        group.DOKill();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        group.gameObject.SetActive(false);
    }
}