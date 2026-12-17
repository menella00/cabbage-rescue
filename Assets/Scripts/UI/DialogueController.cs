using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class DialogueController : MonoBehaviour
{
    [Header("Элементы диалогового окна")]
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private Image portraitImage;
    [SerializeField] private Text speakerText;
    [SerializeField] private Text dialogueText;
    [SerializeField] private Text counterText;
    [SerializeField] private Button nextButton;
    [SerializeField] private float fadeDuration = 0.25f;

    private DialogueSlide[] currentSlides;
    private int currentIndex;
    private Action onFinished;
    private bool isActive;
    private bool isAnimating;

    private void Awake()
    {
        if (nextButton != null)
            nextButton.onClick.AddListener(NextSlide);

        if (panelGroup != null)
        {
            panelGroup.alpha = 0f;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;
            panelGroup.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (!isActive || isAnimating) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            NextSlide();
        }
    }

    public void StartDialogue(DialogueSlide[] slides, Action onComplete)
    {
        if (slides == null || slides.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        currentSlides = slides;
        currentIndex = 0;
        onFinished = onComplete;
        isActive = true;
        isAnimating = true;

        ShowCurrentSlide();

        if (panelGroup != null)
        {
            panelGroup.DOKill();
            panelGroup.gameObject.SetActive(true);
            panelGroup.alpha = 0f;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = true;
            panelGroup.DOFade(1f, fadeDuration).SetUpdate(true).OnComplete(() =>
            {
                isAnimating = false;
                panelGroup.interactable = true;
            });
        }
        else
        {
            isAnimating = false;
        }
    }

    public void NextSlide()
    {
        if (!isActive || isAnimating) return;

        currentIndex++;
        if (currentSlides != null && currentIndex < currentSlides.Length)
        {
            ShowCurrentSlide();
            return;
        }

        CloseDialogue();
    }

    private void ShowCurrentSlide()
    {
        DialogueSlide slide = currentSlides[currentIndex];
        if (speakerText != null) speakerText.text = slide.speakerName;
        if (dialogueText != null) dialogueText.text = slide.text;
        if (counterText != null) counterText.text = $"{currentIndex + 1} / {currentSlides.Length} (Пробел / Клик)";

        if (portraitImage != null)
        {
            portraitImage.sprite = slide.portrait;
            portraitImage.enabled = slide.portrait != null;
        }
    }

    private void CloseDialogue()
    {
        isActive = false;
        isAnimating = true;

        if (panelGroup != null)
        {
            panelGroup.DOKill();
            panelGroup.interactable = false;
            panelGroup.DOFade(0f, fadeDuration).SetUpdate(true).OnComplete(() =>
            {
                panelGroup.blocksRaycasts = false;
                panelGroup.gameObject.SetActive(false);
                isAnimating = false;
                onFinished?.Invoke();
            });
        }
        else
        {
            isAnimating = false;
            onFinished?.Invoke();
        }
    }
}