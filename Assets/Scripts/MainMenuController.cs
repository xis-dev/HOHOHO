using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "MainGame";
    [SerializeField] private string tutorialSceneName = "TutorialGame";
    
    [Header("Main")]
    [SerializeField] private GameObject mainPrompt;
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button quitButton;

    [Header("Tutorial")]
    [SerializeField] private GameObject tutorialPrompt;

    [SerializeField] private Button tutorialYes;
    [SerializeField] private Button tutorialNo;
    

    private void Awake()
    {
        
        mainPrompt?.SetActive(true);
        startGameButton?.onClick.AddListener(StartWithoutTutorial);
        quitButton?.onClick.AddListener(QuitGame);
        
        
        tutorialPrompt?.SetActive(false);
        tutorialYes?.onClick.AddListener(StartWithoutTutorial);
        tutorialNo?.onClick.AddListener(StartWithTutorial);
    }

    private void ShowTutorialPrompt()
    {
        mainPrompt.SetActive(false);
        tutorialPrompt.SetActive(true);
    }

    private void StartWithoutTutorial()
    {
        SceneManager.LoadScene(gameplaySceneName);
    }

    private void StartWithTutorial()
    {
        SceneManager.LoadScene(tutorialSceneName);
    }

    private void QuitGame()
    {
        Application.Quit();
    }
}
