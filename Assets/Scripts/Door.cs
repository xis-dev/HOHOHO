using System;
using System.Collections.Generic;
using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField] private Door destinationDoor;
    [SerializeField] private Transform arrivalPoint;
    [SerializeField] private PlayableArea playableArea;
    [SerializeField] private GameObject interactionPrompt;

    private readonly HashSet<PlayerCharacter> _playersInRange = new HashSet<PlayerCharacter>();

    public Transform ArrivalPoint => arrivalPoint ? arrivalPoint : transform;
    public PlayableArea Area => playableArea ? playableArea : GetComponentInParent<PlayableArea>();

    private void Awake()
    {
        if (interactionPrompt) interactionPrompt.SetActive(false);
    }

    private void Start()
    {
        playableArea = GetComponentInParent<PlayableArea>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerCharacter player = other.GetComponentInParent<PlayerCharacter>();
        if (!player || !_playersInRange.Add(player)) return;

        player.RegisterNearbyDoor(this);
        if (interactionPrompt) interactionPrompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerCharacter player = other.GetComponentInParent<PlayerCharacter>();
        if (!player || !_playersInRange.Remove(player)) return;

        player.UnregisterNearbyDoor(this);
        if (_playersInRange.Count == 0 && interactionPrompt)
        {
            interactionPrompt.SetActive(false);
        }
    }

    private void OnDisable()
    {
        foreach (var player in _playersInRange)
        {
            if (player) player.UnregisterNearbyDoor(this);
        }

        _playersInRange.Clear();
        if (interactionPrompt) interactionPrompt.SetActive(false);
    }

    public void Interact()
    {
        if (_playersInRange.Count == 0) return;

        if (!destinationDoor)
        {
            Debug.LogError($"[Door] No destination door is assigned to '{name}'.", this);
            return;
        }

        if (!GameManager.Instance)
        {
            Debug.LogError("[Door] Cannot travel because there is no GameManager.", this);
            return;
        }

        GameManager.Instance.TryTravelToDoor(destinationDoor);
    }
}
