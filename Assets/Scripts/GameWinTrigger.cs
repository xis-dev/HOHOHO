
using System;
using UnityEngine;

public class GameWinTrigger : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            GameManager.Instance.WinGame();
        }
    }
}