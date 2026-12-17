using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    private const string BestScoreKey = "CabbageGame_BestScore";
    private static bool skipMenuOnReload;

    [Header("Основные компоненты")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private PlayerInteractor playerInteractor;
    [SerializeField] private MerchantCart merchantCart;
    [SerializeField] private MenuAndHUDController uiController;
    [SerializeField] private DialogueController dialogueController;

    [Header("Сюжетные диалоги (Визуальная новелла)")]
    [SerializeField] private DialogueSlide[] introSlides;
    [SerializeField] private DialogueSlide[] winSlides;
    [SerializeField] private DialogueSlide[] loseSlides;

    private bool isPlaying;
    private float playTime;

    private void OnEnable()
    {
        if (merchantCart != null)
        {
            merchantCart.OnCartChanged += RefreshCartUI;
            merchantCart.OnVictory += HandleVictory;
            merchantCart.OnDefeat += HandleDefeat;
        }

        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged += RefreshInventoryUI;
            playerInventory.OnStatusMessage += HandleStatusMessage;
        }

        if (playerInteractor != null)
        {
            playerInteractor.OnPromptChanged += HandlePromptChanged;
        }

        if (uiController != null)
        {
            uiController.OnPlayClicked += StartIntroSequence;
            uiController.OnRestartClicked += RestartGameplay;
            uiController.OnBackToMenuClicked += ReturnToMenu;
        }
    }

    private void OnDisable()
    {
        if (merchantCart != null)
        {
            merchantCart.OnCartChanged -= RefreshCartUI;
            merchantCart.OnVictory -= HandleVictory;
            merchantCart.OnDefeat -= HandleDefeat;
        }

        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -= RefreshInventoryUI;
            playerInventory.OnStatusMessage -= HandleStatusMessage;
        }

        if (playerInteractor != null)
        {
            playerInteractor.OnPromptChanged -= HandlePromptChanged;
        }

        if (uiController != null)
        {
            uiController.OnPlayClicked -= StartIntroSequence;
            uiController.OnRestartClicked -= RestartGameplay;
            uiController.OnBackToMenuClicked -= ReturnToMenu;
        }
    }

    private void Start()
    {
        SetGameplayEnabled(false);
        RefreshCartUI();
        RefreshInventoryUI();

        if (skipMenuOnReload)
        {
            skipMenuOnReload = false;
            BeginGameplay();
        }
        else if (uiController != null)
        {
            uiController.ShowMainMenu(GetBestScore());
        }
    }

    private void Update()
    {
        if (isPlaying)
        {
            playTime += Time.deltaTime;
        }
    }

    private void StartIntroSequence()
    {
        if (dialogueController != null && introSlides != null && introSlides.Length > 0)
        {
            dialogueController.StartDialogue(introSlides, BeginGameplay);
        }
        else
        {
            BeginGameplay();
        }
    }

    private void BeginGameplay()
    {
        playTime = 0f;
        isPlaying = true;
        SetGameplayEnabled(true);
        RefreshCartUI();
        RefreshInventoryUI();
        uiController?.ShowHUD(GetBestScore());
    }

    private void HandleVictory()
    {
        if (!isPlaying) return;
        isPlaying = false;
        SetGameplayEnabled(false);

        int hpScore = merchantCart != null ? Mathf.RoundToInt(merchantCart.CurrentDurability * 10f) : 0;
        int timeBonus = Mathf.Max(0, Mathf.RoundToInt(300f - playTime * 2f));
        int totalScore = hpScore + timeBonus;

        int bestScore = SaveIfBestScore(totalScore);

        void ShowVictoryUI()
        {
            int delivered = merchantCart != null ? merchantCart.DeliveredCabbage : 0;
            int target = merchantCart != null ? merchantCart.TargetCabbage : 0;
            uiController?.ShowEndScreen(true, totalScore, bestScore, delivered, target);
        }

        uiController?.HideHUD(() =>
        {
            if (dialogueController != null && winSlides != null && winSlides.Length > 0)
                dialogueController.StartDialogue(winSlides, ShowVictoryUI);
            else
                ShowVictoryUI();
        });
    }

    private void HandleDefeat()
    {
        if (!isPlaying) return;
        isPlaying = false;
        SetGameplayEnabled(false);

        int bestScore = GetBestScore();

        void ShowDefeatUI()
        {
            int delivered = merchantCart != null ? merchantCart.DeliveredCabbage : 0;
            int target = merchantCart != null ? merchantCart.TargetCabbage : 0;
            uiController?.ShowEndScreen(false, 0, bestScore, delivered, target);
        }

        uiController?.HideHUD(() =>
        {
            if (dialogueController != null && loseSlides != null && loseSlides.Length > 0)
                dialogueController.StartDialogue(loseSlides, ShowDefeatUI);
            else
                ShowDefeatUI();
        });
    }

    private void RestartGameplay()
    {
        skipMenuOnReload = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ReturnToMenu()
    {
        skipMenuOnReload = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void SetGameplayEnabled(bool enabledState)
    {
        if (playerController != null) playerController.CanMove = enabledState;
        if (playerInteractor != null) playerInteractor.CanInteract = enabledState;
        if (merchantCart != null) merchantCart.SetGameActive(enabledState);
    }

    private void RefreshCartUI()
    {
        if (merchantCart == null || uiController == null) return;
        uiController.UpdateCartUI(
            merchantCart.CurrentDurability,
            merchantCart.MaxDurability,
            merchantCart.DeliveredCabbage,
            merchantCart.TargetCabbage
        );
    }

    private void RefreshInventoryUI()
    {
        if (playerInventory == null || uiController == null) return;
        uiController.UpdateInventoryUI(
            playerInventory.CabbageCount,
            playerInventory.RepairCount,
            playerInventory.CurrentItemCount,
            playerInventory.MaxCapacity
        );
    }

    private void HandlePromptChanged(string prompt) => uiController?.UpdatePrompt(prompt);
    private void HandleStatusMessage(string msg) => uiController?.ShowStatusToast(msg);

    private int GetBestScore() => PlayerPrefs.GetInt(BestScoreKey, 0);

    private int SaveIfBestScore(int newScore)
    {
        int currentBest = GetBestScore();
        if (newScore > currentBest)
        {
            PlayerPrefs.SetInt(BestScoreKey, newScore);
            PlayerPrefs.Save();
            return newScore;
        }
        return currentBest;
    }
}