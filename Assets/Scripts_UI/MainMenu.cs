using Unity.FPS.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    InGameMenuManager optionsMenu;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        optionsMenu = FindAnyObjectByType<InGameMenuManager>(FindObjectsInactive.Include);
        if (optionsMenu != null)
        {
            optionsMenu.ExternallyManaged = true;
            optionsMenu.EnsureInitialized();
            if (optionsMenu.MenuRoot != null)
                optionsMenu.MenuRoot.SetActive(false);

            EnsureCloseButton(optionsMenu);
        }
    }

    void Update()
    {
        if (optionsMenu != null && optionsMenu.IsOptionsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            optionsMenu.HandleExternalEscape();
        }
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("Tutorial");
    }

    public void OpenOptions()
    {
        if (optionsMenu == null)
        {
            optionsMenu = FindAnyObjectByType<InGameMenuManager>(FindObjectsInactive.Include);
            if (optionsMenu != null)
            {
                optionsMenu.ExternallyManaged = true;
                EnsureCloseButton(optionsMenu);
            }
        }

        if (optionsMenu != null)
        {
            optionsMenu.OpenAsOptionsPanel();
        }
    }

    public void QuitGame()
    {
        Debug.Log("Quit Pressed");
        Application.Quit();
    }

    static void EnsureCloseButton(InGameMenuManager menu)
    {
        if (menu == null || menu.MenuRoot == null || menu.ControlImage == null)
            return;

        // InGameMenu.prefab only has CloseButton inside ControlImage (GameManager adds the root CloseButton).
        // Clone the Controls CloseButton onto MenuRoot so the player can close Options by clicking in MainMenu too.
        Transform menuRoot = menu.MenuRoot.transform;
        for (int i = 0; i < menuRoot.childCount; i++)
        {
            Transform child = menuRoot.GetChild(i);
            if (child.name == "OptionsCloseButton")
                return;
        }

        Transform template = menu.ControlImage.transform.Find("CloseButton");
        if (template == null)
            return;

        GameObject closeObj = Instantiate(template.gameObject, menuRoot);
        closeObj.name = "OptionsCloseButton";
        closeObj.SetActive(true);
        if (closeObj.TryGetComponent<Button>(out var btn))
        {
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(menu.ClosePauseMenu);
        }
    }
}
