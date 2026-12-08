using Unity.FPS.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public CanvasGroup pauseMenuGroup;
    public GameObject pauseBlur;
    public GameObject hudCanvas;
    public RectTransform pausePanel;
    public float fadeSpeed = 5f;
    public float slideSpeed = 3000f;

    float shownX;
    float hiddenX;
    bool isPaused = false;
    bool isOptionsOpen = false;
    InGameMenuManager optionsMenu;

    void Start()
    {
        Time.timeScale = 1f;

        // Take over the FPS Microgame InGameMenuManager as the Options panel so it does not compete for Escape or re-lock the cursor.
        var legacyMenus = FindObjectsByType<InGameMenuManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var legacyMenu in legacyMenus)
        {
            legacyMenu.ExternallyManaged = true;
            legacyMenu.EnsureInitialized();
            if (legacyMenu.MenuRoot != null)
            {
                legacyMenu.MenuRoot.SetActive(false);
            }
            if (optionsMenu == null)
            {
                optionsMenu = legacyMenu;
                optionsMenu.OnExternalCloseRequested += HandleOptionsClosed;
            }
        }

        if (pauseMenuGroup != null)
        {
            pauseMenuGroup.alpha = 0f;
            pauseMenuGroup.interactable = false;
            pauseMenuGroup.blocksRaycasts = false;
        }

        if (pauseBlur != null)
        {
            pauseBlur.SetActive(false);
        }

        if (pausePanel != null)
        {
            shownX = pausePanel.anchoredPosition.x;
            hiddenX = shownX - 800f;
            pausePanel.anchoredPosition = new Vector2(hiddenX, pausePanel.anchoredPosition.y);
        }
    }

    void OnDestroy()
    {
        if (optionsMenu != null)
        {
            optionsMenu.OnExternalCloseRequested -= HandleOptionsClosed;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isOptionsOpen && optionsMenu != null && optionsMenu.HandleExternalEscape())
            {
                return;
            }

            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        bool showPausePanel = isPaused && !isOptionsOpen;
        float targetAlpha = showPausePanel ? 1f : 0f;
        float targetX = showPausePanel ? shownX : hiddenX;

        if (pauseMenuGroup != null)
        {
            pauseMenuGroup.alpha = Mathf.MoveTowards(pauseMenuGroup.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);
        }

        if (pausePanel != null)
        {
            float newX = Mathf.MoveTowards(pausePanel.anchoredPosition.x, targetX, slideSpeed * Time.unscaledDeltaTime);
            pausePanel.anchoredPosition = new Vector2(newX, pausePanel.anchoredPosition.y);
        }
    }

    public void Pause()
    {
        isPaused = true;
        isOptionsOpen = false;
        Time.timeScale = 0f;
        if (pauseBlur != null) pauseBlur.SetActive(true);
        if (hudCanvas != null) hudCanvas.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (pauseMenuGroup != null)
        {
            pauseMenuGroup.interactable = true;
            pauseMenuGroup.blocksRaycasts = true;
        }
    }

    public void OpenOptions()
    {
        if (optionsMenu == null)
        {
            optionsMenu = FindAnyObjectByType<InGameMenuManager>(FindObjectsInactive.Include);
            if (optionsMenu != null)
            {
                optionsMenu.ExternallyManaged = true;
                optionsMenu.OnExternalCloseRequested += HandleOptionsClosed;
            }
        }

        if (optionsMenu == null)
            return;

        isOptionsOpen = true;
        if (pauseMenuGroup != null)
        {
            pauseMenuGroup.interactable = false;
            pauseMenuGroup.blocksRaycasts = false;
            pauseMenuGroup.alpha = 0f;
        }

        optionsMenu.OpenAsOptionsPanel();
    }

    void HandleOptionsClosed()
    {
        isOptionsOpen = false;
        if (isPaused)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (pauseMenuGroup != null)
            {
                pauseMenuGroup.interactable = true;
                pauseMenuGroup.blocksRaycasts = true;
            }
        }
    }

    public void Resume()
    {
        isPaused = false;
        isOptionsOpen = false;
        if (optionsMenu != null && optionsMenu.MenuRoot != null)
            optionsMenu.MenuRoot.SetActive(false);

        Time.timeScale = 1f;
        if (pauseBlur != null) pauseBlur.SetActive(false);
        if (hudCanvas != null) hudCanvas.SetActive(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (pauseMenuGroup != null)
        {
            pauseMenuGroup.interactable = false;
            pauseMenuGroup.blocksRaycasts = false;
        }
    }

    public void Restart()
    {
        isOptionsOpen = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitToMainMenu()
    {
        isOptionsOpen = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
