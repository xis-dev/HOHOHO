using System.Collections;
using Unity.Cinemachine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[AutoStaticsCleanup]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private PlayerSpawnPoint startingSpawnPoint;
    [SerializeField, Min(0f)] private float fadeDuration = 0.35f;
    [SerializeField, Min(0f)] private float minimumBlackDuration = 0.5f;

    private PlayerCharacter _player;
    private Health _playerHealth;
    private PlayableArea _activeArea;
    private Image _fadeImage;
    private Coroutine _transitionRoutine;
    private CinemachineConfiner2D _confiner;
    private bool _isTransitioning;
    private bool _deathRestartPending;

    public PlayableArea ActiveArea => _activeArea;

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

        CreateTransitionOverlay();
    }

    private void Start()
    {
        if (!playerPrefab)
        {
            Debug.LogError("[GameManager] Player prefab is not assigned.", this);
            enabled = false;
            return;
        }

        if (!startingSpawnPoint) startingSpawnPoint = FindAnyObjectByType<PlayerSpawnPoint>();
        if (!startingSpawnPoint)
        {
            Debug.LogError("[GameManager] No starting PlayerSpawnPoint was found.", this);
            enabled = false;
            return;
        }

        GameObject playerObj = Instantiate(playerPrefab, startingSpawnPoint.transform.position, startingSpawnPoint.transform.rotation);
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
        }
        else
        {
            Debug.LogError("[GameManager] The player prefab has no Health component.", playerObj);
        }

        CinemachineCamera camera = FindAnyObjectByType<CinemachineCamera>();
        if (camera) camera.Target.TrackingTarget = playerObj.transform;
        _confiner = camera?.GetComponentInChildren<CinemachineConfiner2D>();

        _activeArea = startingSpawnPoint.GetComponentInParent<PlayableArea>();
        if (!_activeArea) _activeArea = FindAreaAt(playerObj.transform.position);
        UpdateCameraConfiner();
    }

    private void OnDestroy()
    {
        if (_playerHealth) _playerHealth.OnDeath -= HandlePlayerDeath;
        if (Instance == this) Instance = null;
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
        Debug.LogWarning("[GameManager] Game Over. Restarting at the starting area.", this);
        if (_isTransitioning)
        {
            _deathRestartPending = true;
            return;
        }

        _transitionRoutine = StartCoroutine(RestartAtStart());
    }

    private IEnumerator RestartAtStart()
    {
        yield return TransitionTo(
            startingSpawnPoint.transform,
            startingSpawnPoint.GetComponentInParent<PlayableArea>(),
            true);
    }

    private IEnumerator TransitionTo(Transform destination, PlayableArea destinationArea, bool restoreHealth)
    {
        _isTransitioning = true;
        _player.SetGameplayInputEnabled(false);
        yield return FadeTo(1f);

        float blackStartTime = Time.unscaledTime;
        _player.TeleportTo(destination);
        if (restoreHealth && _playerHealth) _playerHealth.RestoreToFull();
        _activeArea = destinationArea ? destinationArea : FindAreaAt(destination.position);
        UpdateCameraConfiner();

        float remainingBlackTime = Mathf.Max(0f, minimumBlackDuration) - (Time.unscaledTime - blackStartTime);
        if (remainingBlackTime > 0f) yield return new WaitForSecondsRealtime(remainingBlackTime);

        yield return FadeTo(0f);
        FinishTransition();
    }

    private void FinishTransition()
    {
        _isTransitioning = false;
        _transitionRoutine = null;

        if (_deathRestartPending)
        {
            _deathRestartPending = false;
            _transitionRoutine = StartCoroutine(RestartAtStart());
            return;
        }
        

        _player.SetGameplayInputEnabled(true);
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
            SetFadeAlpha(Mathf.Lerp(startingAlpha, targetAlpha, Mathf.Clamp01(elapsed / fadeDuration)));
            yield return null;
        }

        SetFadeAlpha(targetAlpha);
    }

    private void SetFadeAlpha(float alpha)
    {
        Color color = _fadeImage.color;
        color.a = alpha;
        _fadeImage.color = color;
    }

    private void CreateTransitionOverlay()
    {
        GameObject canvasObject = new GameObject("ScreenTransition");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        GameObject imageObject = new GameObject("Fade");
        imageObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rectTransform = imageObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        _fadeImage = imageObject.AddComponent<Image>();
        _fadeImage.color = new Color(0f, 0f, 0f, 0f);
        _fadeImage.raycastTarget = false;
    }

    private PlayableArea FindAreaAt(Vector3 position)
    {
        PlayableArea[] areas = FindObjectsByType<PlayableArea>(FindObjectsSortMode.None);
        foreach (PlayableArea area in areas)
        {
            if (area.Contains(position)) return area;
        }

        return null;
    }

    private void UpdateCameraConfiner()
    {
        if (!_confiner || !_activeArea) return;
        if (!_activeArea.AreaBounds)
        {
            Debug.LogError($"[GameManager] Playable area '{_activeArea.name}' has no bounds for the camera confiner.", _activeArea);
            return;
        }

        _confiner.BoundingShape2D = _activeArea.AreaBounds;
        _confiner.InvalidateBoundingShapeCache();
    }
}
