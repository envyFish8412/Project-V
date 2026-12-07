using UnityEngine;
using UnityEngine.SceneManagement;


public class MainMenu : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState= CursorLockMode.None;
        Cursor.visible= true;
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("Tutorial");

    }
    public void QuitGame()
    {
        Debug.Log("Quit Pressed");
        Application.Quit();
    }
}
