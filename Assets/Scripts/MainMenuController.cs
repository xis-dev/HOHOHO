using TMPro;
using UnityEngine;
using UnityEngine.Audio;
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

    [Header("Settings")] 
    [SerializeField] private GameObject settingsRoot;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button settingsBackButton;
    
    [SerializeField] private AudioMixer volumeMixer;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Dropdown inputUIDropdown;
    

    private void Awake()
    {
        
        mainPrompt?.SetActive(true);
        startGameButton?.onClick.AddListener(StartWithoutTutorial);
        quitButton?.onClick.AddListener(QuitGame);
        
        
        tutorialPrompt?.SetActive(false);
        tutorialYes?.onClick.AddListener(StartWithoutTutorial);
        tutorialNo?.onClick.AddListener(StartWithTutorial);
        
    }

    private void ShowSettings()
    {
        settingsRoot?.SetActive(true);
        mainPrompt?.SetActive(false);
    }

    private void SettingsBack()
    {
        settingsRoot?.SetActive(false);
        mainPrompt?.SetActive(true);
    }

    private void VolumeChanged(float volume)
    {
        if (volumeMixer) volumeMixer.SetFloat("MasterVolume", Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f);
    }

    private void UIDropdown(int idx)
    {
        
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
