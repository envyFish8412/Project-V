using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public CanvasGroup pauseMenuGroup;
    public GameObject pauseBlur;
    public GameObject hudCanvas;
    public RectTransform pausePanel;
    public  float fadeSpeed = 5f;
    public float slideSpeed= 3000f;

    float shownX;
    float hiddenX;
    bool isPaused= false;
    
    
    void Start()
    {    
        pauseMenuGroup.alpha= 0f;
        pauseBlur.SetActive(false);
        shownX= pausePanel.anchoredPosition.x;
        hiddenX = shownX-800f;
        pausePanel.anchoredPosition = new Vector2(hiddenX, pausePanel.anchoredPosition.y);
        pauseMenuGroup.interactable = false;
        pauseMenuGroup.blocksRaycasts = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {

            if(isPaused)
            {
                Resume();
            
            }
            else
            {
                Pause();
            }
        }
        float targetAlpha= 0f;
        float targetX= hiddenX;

        if(isPaused)
        {
            targetAlpha = 1f;
            targetX = shownX;
        }
        pauseMenuGroup.alpha= Mathf.MoveTowards(pauseMenuGroup.alpha, targetAlpha, fadeSpeed* Time.unscaledDeltaTime);

        float newX = Mathf.MoveTowards(pausePanel.anchoredPosition.x, targetX,slideSpeed*Time.unscaledDeltaTime);
        pausePanel.anchoredPosition= new Vector2(newX, pausePanel.anchoredPosition.y);
    }
    public void Pause()
    {
        isPaused=true;
        Time.timeScale= 0f;
        pauseBlur.SetActive(true);
        hudCanvas.SetActive(false);
        Cursor.lockState= CursorLockMode.None;
        Cursor.visible = true;
        pauseMenuGroup.interactable = true;
        pauseMenuGroup.blocksRaycasts = true;

    }
    public void Resume()
    {
        isPaused= false;
        Time.timeScale = 1f;
        pauseBlur.SetActive(false);
        hudCanvas.SetActive(true);
        Cursor.lockState= CursorLockMode.Locked;
        Cursor.visible = false;
        pauseMenuGroup.interactable = false;
        pauseMenuGroup.blocksRaycasts = false;
    }
    public void Restart()
    {
        Time.timeScale= 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    public void QuitToMainMenu()
    {
        Time.timeScale= 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
