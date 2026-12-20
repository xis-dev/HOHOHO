using System.Collections;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[AutoStaticsCleanup]
public partial class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [System.Serializable]
    public struct KeyIcons
    {
        public Sprite shootKey;
        public Image shootIcon;

        public Sprite moveLeftKey;
        public Image moveLeftIcon;

        public Sprite moveRightKey;
        public Image moveRightIcon;

        public Sprite jumpKey;
        public Image jumpIcon;
    }

    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private PlayerSpawnPoint startingSpawnPoint;
    [SerializeField, Min(0f)] private float fadeDuration = 0.35f;
    [SerializeField, Min(0f)] private float minimumBlackDuration = 0.5f;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [SerializeField] private GameObject pauseMenuRoot;
    [SerializeField] private GameObject gameOverMenuRoot;
    [SerializeField] private GameObject gameWinMenuRoot;
    [SerializeField] private GameObject pauseSettingsRoot;

    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseMainMenuButton;
    [SerializeField] private Button pauseSettingsButton;
    [SerializeField] private Button gameOverRestartButton;
    [SerializeField] private Button gameOverMainMenuButton;
    [SerializeField] private Text gameOverMessageText;

    [SerializeField] private Button gameWinRestartButton;
    [SerializeField] private Button gameWinMainMenuButton;
    [SerializeField] private Text gameWinMessageText;

    [SerializeField] private TMP_Text playerHealthText;

    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Button pauseBackButton;
    [SerializeField] private TMP_Dropdown inputUiDropdown;
    [SerializeField] private KeyIcons[] hudKeys;

    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private Image _fadeImage;

    private GameplayActions _gameplayActions;
    private PlayerCharacter _player;
    private Health _playerHealth;
    private PlayableArea _activeArea;
    private Coroutine _transitionRoutine;
    private CinemachineConfiner2D _confiner;

    private int maxPresents = 0;

    private bool _isTransitioning;
    private bool _gameOverPending;
    private bool _winPending;
    private bool _isPaused;
    private bool _isGameOver;

    private static readonly Color NormalButtonColor = new Color32(175, 175, 175, 255);

    public PlayableArea ActiveArea => _activeArea;
    public PlayerCharacter Player => _player;
    public bool IsTransitioning => _isTransitioning;

    public bool IsAreaActive(PlayableArea area)
    {
        return area && area == _activeArea && _player && area.Contains(_player.transform.position);
    }

    private void Awake()
    {
        if (!Instance)
        {
            Instance = this;
        }
        else
        {
            Debug.LogError("[GameManager] Multiple instances of GameManager found!");
            Destroy(gameObject);
            return;
        }

        InitializeMenuButtons();
        maxPresents = 0;
    }

    private void Start()
    {
        if (!playerPrefab)
        {
            Debug.LogError("[GameManager] Player prefab is not assigned.", this);
            enabled = false;
            return;
        }

        if (!startingSpawnPoint)
            startingSpawnPoint = FindAnyObjectByType<PlayerSpawnPoint>();

        if (!startingSpawnPoint)
        {
            Debug.LogError("[GameManager] No starting PlayerSpawnPoint was found.", this);
            enabled = false;
            return;
        }

        GameObject playerObj = Instantiate(
            playerPrefab,
            startingSpawnPoint.transform.position,
            startingSpawnPoint.transform.rotation
        );

        _player = playerObj.GetComponent<PlayerCharacter>();

        if (!_player)
        {
            Debug.LogError("[GameManager] The player prefab has no PlayerCharacter component.", playerObj);
            enabled = false;
            return;
        }

        _playerHealth = playerObj.GetComponent<Health>();

        if (_playerHealth)
        {
            _playerHealth.OnDeath += HandlePlayerDeath;
            _playerHealth.OnHealthChanged += HandlePlayerHealthChanged;
            HandlePlayerHealthChanged(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
        }
        else
        {
            Debug.LogError("[GameManager] The player prefab has no Health component.", playerObj);
        }

        CinemachineCamera camera = FindAnyObjectByType<CinemachineCamera>();

        if (camera)
        {
            camera.Target.TrackingTarget = playerObj.transform;
            _confiner = camera.GetComponentInChildren<CinemachineConfiner2D>();
        }

        _activeArea = startingSpawnPoint.GetComponentInParent<PlayableArea>();

        if (!_activeArea)
            _activeArea = FindAreaAt(playerObj.transform.position);

        UpdateCameraConfiner();
    }

    public void PlayerPresentPickup()
    {
        ++maxPresents;
    }

    private void Update()
    {
        if (_isGameOver || _isTransitioning) return;

        UpdateActiveArea();
    }

    private void OnDestroy()
    {
        if (_playerHealth)
        {
            _playerHealth.OnDeath -= HandlePlayerDeath;
            _playerHealth.OnHealthChanged -= HandlePlayerHealthChanged;
        }

        if (_gameplayActions != null)
        {
            _gameplayActions.Menu.Pause.performed -= HandlePaused;
            _gameplayActions.Disable();
            _gameplayActions.Dispose();
            _gameplayActions = null;
        }

        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }

    public bool TryTravelToDoor(Door destinationDoor)
    {
        if (!destinationDoor)
        {
            Debug.LogError("[GameManager] Cannot travel to a missing destination door.", this);
            return false;
        }

        if (!_player || _isTransitioning) return false;

        _transitionRoutine = StartCoroutine(TravelToDoor(destinationDoor));
        return true;
    }

    private IEnumerator TravelToDoor(Door destinationDoor)
    {
        yield return TransitionTo(destinationDoor.ArrivalPoint, destinationDoor.Area, false);
    }

    private void HandlePlayerDeath()
    {
        if (_isGameOver) return;

        Debug.LogWarning("[GameManager] Game Over.", this);

        if (_isTransitioning)
        {
            _gameOverPending = true;
            return;
        }

        ShowGameOver();
    }

    private void HandlePlayerHealthChanged(float currentHealth, float _)
    {
        if (playerHealthText)
            playerHealthText.text = ((int)currentHealth).ToString();
    }

    private void ShowGameOver()
    {
        _isGameOver = true;
        _isPaused = false;

        if (gameOverMessageText && _playerHealth)
            gameOverMessageText.text = $"Max presents stolen: {(int)maxPresents}";

        if (pauseMenuRoot) pauseMenuRoot.SetActive(false);
        if (pauseSettingsRoot) pauseSettingsRoot.SetActive(false);

        if (gameOverMenuRoot)
        {
            gameOverMenuRoot.SetActive(true);
            SelectFirst(gameOverMenuRoot, gameOverRestartButton);
        }

        if (_player)
            _player.SetGameplayInputEnabled(false);

        Time.timeScale = 0f;
    }

    public void WinGame()
    {
        if (_isGameOver || _winPending || !_player) return;

        if (_isTransitioning)
        {
            _winPending = true;
            return;
        }

        ShowWin();
    }

    private void ShowWin()
    {
        _isGameOver = true;
        _isPaused = false;

        if (gameWinMessageText && _playerHealth)
            gameWinMessageText.text = $"Presents stolen: {(int)_playerHealth.MaxHealth}";

        if (pauseMenuRoot) pauseMenuRoot.SetActive(false);
        if (pauseSettingsRoot) pauseSettingsRoot.SetActive(false);

        if (gameWinMenuRoot)
        {
            gameWinMenuRoot.SetActive(true);
            SelectFirst(gameWinMenuRoot, gameWinRestartButton);
        }

        if (_player)
            _player.SetGameplayInputEnabled(false);

        Time.timeScale = 0f;
    }

    private IEnumerator TransitionTo(Transform destination, PlayableArea destinationArea, bool restoreHealth)
    {
        if (!_player || !destination)
            yield break;

        _isTransitioning = true;
        _player.SetGameplayInputEnabled(false);

        yield return FadeTo(1f);

        float blackStartTime = Time.unscaledTime;

        _player.TeleportTo(destination);

        if (restoreHealth && _playerHealth)
            _playerHealth.RestoreToFull();

        _activeArea = destinationArea ? destinationArea : FindAreaAt(destination.position);

        UpdateCameraConfiner();

        float remainingBlackTime = Mathf.Max(0f, minimumBlackDuration)
                                   - (Time.unscaledTime - blackStartTime);

        if (remainingBlackTime > 0f)
            yield return new WaitForSecondsRealtime(remainingBlackTime);

        yield return FadeTo(0f);

        FinishTransition();
    }

    private void FinishTransition()
    {
        _isTransitioning = false;
        _transitionRoutine = null;

        if (_gameOverPending)
        {
            _gameOverPending = false;
            _winPending = false;
            ShowGameOver();
            return;
        }

        if (_winPending)
        {
            _winPending = false;
            ShowWin();
            return;
        }

        if (_player)
            _player.SetGameplayInputEnabled(true);
    }

    private void SetPaused(bool isPaused)
    {
        if (_isGameOver || _isTransitioning) return;

        if (pauseSettingsRoot && pauseSettingsRoot.activeSelf)
        {
            pauseSettingsRoot.SetActive(false);

            if (pauseMenuRoot)
            {
                pauseMenuRoot.SetActive(true);
                SelectFirst(pauseMenuRoot, resumeButton);
            }

            return;
        }

        _isPaused = isPaused;

        if (pauseMenuRoot)
        {
            pauseMenuRoot.SetActive(isPaused);

            if (isPaused)
                SelectFirst(pauseMenuRoot, resumeButton);
        }

        Time.timeScale = isPaused ? 0f : 1f;

        if (_player)
            _player.SetGameplayInputEnabled(!isPaused);
    }

    private void ResumeGame()
    {
        SetPaused(false);
    }

    private void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(mainMenuSceneName))
            SceneManager.LoadScene(mainMenuSceneName);
        else
            Debug.LogError("[GameManager] Main menu scene name is not assigned.", this);
    }

    private void UIDropdownChange(int idx)
    {
        if (hudKeys == null || idx < 0 || idx >= hudKeys.Length)
            return;

        var icons = hudKeys[idx];

        if (icons.shootIcon) icons.shootIcon.sprite = icons.shootKey;
        if (icons.moveLeftIcon) icons.moveLeftIcon.sprite = icons.moveLeftKey;
        if (icons.moveRightIcon) icons.moveRightIcon.sprite = icons.moveRightKey;
        if (icons.jumpIcon) icons.jumpIcon.sprite = icons.jumpKey;
    }

    private void VolumeSliderChange(float val)
    {
        if (!audioMixer) return;

        audioMixer.SetFloat(
            "MasterVolume",
            Mathf.Log10(Mathf.Max(val, 0.0001f)) * 20f
        );
    }

    private void PauseBackButton()
    {
        if (!pauseMenuRoot || !pauseSettingsRoot) return;
        if (!pauseSettingsRoot.activeSelf) return;

        pauseSettingsRoot.SetActive(false);
        pauseMenuRoot.SetActive(true);

        SelectFirst(pauseMenuRoot, resumeButton);
    }

    private void PauseSettingsButton()
    {
        if (!pauseSettingsRoot || !pauseMenuRoot) return;

        pauseSettingsRoot.SetActive(true);
        pauseMenuRoot.SetActive(false);

        SelectFirst(pauseSettingsRoot, volumeSlider);
    }

    private void InitializeMenuButtons()
    {
        if (!eventSystem)
            eventSystem = FindAnyObjectByType<EventSystem>();

        _gameplayActions = new GameplayActions();
        _gameplayActions.Enable();
        _gameplayActions.Menu.Pause.performed += HandlePaused;

        if (audioMixer && volumeSlider)
        {
            if (audioMixer.GetFloat("MasterVolume", out float volume))
                volumeSlider.value = Mathf.Pow(10f, volume / 20f);
            else
                Debug.LogWarning("[GameManager] MasterVolume parameter not found in AudioMixer.", this);
        }

        if (inputUiDropdown)
        {
            inputUiDropdown.onValueChanged.AddListener(UIDropdownChange);
            inputUiDropdown.value = 0;
            UIDropdownChange(0);
        }

        if (volumeSlider)
            volumeSlider.onValueChanged.AddListener(VolumeSliderChange);

        InitializeButton(resumeButton, ResumeGame, "Resume");
        InitializeButton(pauseRestartButton, RestartLevel, "Pause restart");
        InitializeButton(pauseMainMenuButton, ReturnToMainMenu, "Pause main menu");
        InitializeButton(pauseSettingsButton, PauseSettingsButton, "Pause settings");
        InitializeButton(pauseBackButton, PauseBackButton, "Pause back");
        InitializeButton(gameOverRestartButton, RestartLevel, "Game over restart");
        InitializeButton(gameOverMainMenuButton, ReturnToMainMenu, "Game over main menu");
        InitializeButton(gameWinRestartButton, RestartLevel, "Game win restart");
        InitializeButton(gameWinMainMenuButton, ReturnToMainMenu, "Game win main menu");

        if (pauseMenuRoot)
            pauseMenuRoot.SetActive(false);
        else
            Debug.LogError("[GameManager] Pause menu root is not assigned.", this);

        if (pauseSettingsRoot)
            pauseSettingsRoot.SetActive(false);

        if (gameOverMenuRoot)
            gameOverMenuRoot.SetActive(false);
        else
            Debug.LogError("[GameManager] Game over menu root is not assigned.", this);

        if (gameWinMenuRoot)
            gameWinMenuRoot.SetActive(false);
        else
            Debug.LogError("[GameManager] Game win menu root is not assigned.", this);

        if (!playerHealthText)
            Debug.LogError("[GameManager] Player health text is not assigned.", this);

        if (!gameOverMessageText)
            Debug.LogError("[GameManager] Game over message text is not assigned.", this);

        if (!gameWinMessageText)
            Debug.LogError("[GameManager] Game win message text is not assigned.", this);
    }

    private void InitializeButton(Button button, UnityEngine.Events.UnityAction action, string buttonName)
    {
        if (!button)
        {
            Debug.LogError($"[GameManager] {buttonName} button is not assigned.", this);
            return;
        }

        button.onClick.AddListener(action);

        ColorBlock colors = button.colors;
        colors.normalColor = NormalButtonColor;
        button.colors = colors;
    }

    private void SelectFirst(GameObject root, Selectable firstSelected)
    {
        if (!root || !eventSystem || !firstSelected)
            return;

        eventSystem.SetSelectedGameObject(null);
        eventSystem.SetSelectedGameObject(firstSelected.gameObject);
    }

    private void HandlePaused(InputAction.CallbackContext obj)
    {
        SetPaused(!_isPaused);
    }

    private IEnumerator FadeTo(float targetAlpha)
    {
        if (!_fadeImage) yield break;

        float startingAlpha = _fadeImage.color.a;

        if (fadeDuration <= 0f)
        {
            SetFadeAlpha(targetAlpha);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            SetFadeAlpha(
                Mathf.Lerp(startingAlpha, targetAlpha, Mathf.Clamp01(elapsed / fadeDuration))
            );

            yield return null;
        }

        SetFadeAlpha(targetAlpha);
    }

    private void SetFadeAlpha(float alpha)
    {
        if (!_fadeImage) return;

        Color color = _fadeImage.color;
        color.a = alpha;
        _fadeImage.color = color;
    }

    private PlayableArea FindAreaAt(Vector3 position)
    {
        PlayableArea[] areas = FindObjectsByType<PlayableArea>();

        return areas.FirstOrDefault(area => area && area.Contains(position));
    }

    private void UpdateActiveArea()
    {
        if (!_player) return;

        Vector3 playerPosition = _player.transform.position;

        if (_activeArea && _activeArea.Contains(playerPosition))
            return;

        PlayableArea area = FindAreaAt(playerPosition);

        if (area == _activeArea) return;

        _activeArea = area;
        UpdateCameraConfiner();
    }

    private void UpdateCameraConfiner()
    {
        if (!_confiner) return;

        if (!_activeArea)
        {
            _confiner.BoundingShape2D = null;
            _confiner.InvalidateBoundingShapeCache();
            return;
        }

        if (!_activeArea.AreaBounds)
        {
            Debug.LogError(
                $"[GameManager] Playable area '{_activeArea.name}' has no bounds for the camera confiner.",
                _activeArea
            );
            return;
        }

        _confiner.BoundingShape2D = _activeArea.AreaBounds;
        _confiner.InvalidateBoundingShapeCache();
    }
}
