using UnityEngine;
using TMPro;

public class RespawnUI : MonoBehaviour
{
    public static RespawnUI Instance { get; private set; }

    [Header("Respawn UI")]
    public GameObject respawnPanel;
    public TMP_Text respawnCountdownText;

    private void Awake()
    {
        Instance = this;

        HideRespawn();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void ShowRespawn(float remainingTime)
    {
        if (respawnPanel != null)
        {
            respawnPanel.SetActive(true);
        }

        UpdateCountdown(remainingTime);
    }

    public void UpdateCountdown(float remainingTime)
    {
        if (respawnCountdownText != null)
        {
            int seconds = Mathf.CeilToInt(remainingTime);

            respawnCountdownText.text =
                "Respawning in " +
                Mathf.Max(0, seconds) +
                "...";
        }
    }

    public void HideRespawn()
    {
        if (respawnPanel != null)
        {
            respawnPanel.SetActive(false);
        }
    }
}