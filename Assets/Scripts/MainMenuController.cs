using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "SampleScene";
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button quitButton;

    private void Awake()
    {
        if (startGameButton)
        {
            startGameButton.onClick.AddListener(StartGame);
        }

        if (quitButton)
        {
            quitButton.onClick.AddListener(QuitGame);
        }
        
    }

    private void StartGame()
    {
        SceneManager.LoadScene(gameplaySceneName);
    }

    private void QuitGame()
    {
        Application.Quit();
    }
}
