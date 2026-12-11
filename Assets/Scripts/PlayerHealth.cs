
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

public class PlayerHealth : MonoBehaviourPun
{
    [Header("Health")]
    public int maxHealth = 100;
    public Slider healthSlider;

    [Header("Player Visuals")]
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField] private GameObject healthBarCanvas;

    private int currentHealth;

    private bool isDead = false;
    private bool isSpawnProtected = false;
    private bool healthInitialized = false;
    private bool matchEnded = false;

    private Image healthBarFill;
    private Color originalFillColor;

    private Coroutine damageFlashCoroutine;
    private Coroutine respawnCoroutine;
    private Coroutine protectionFlashCoroutine;

    private PlayerMovement playerMovement;
    private PlayerShooting playerShooting;

    private Rigidbody2D playerRigidbody;
    private Collider2D playerCollider;

    public bool IsDead => isDead;

    public bool IsSpawnProtected => isSpawnProtected;

    public int CurrentHealth => currentHealth;

    private bool HasMatchEnded =>
        matchEnded ||
        (HillManager.Instance != null &&
         HillManager.Instance.IsMatchFinished);

    // --------------------------------------------------
    // Initialization
    // --------------------------------------------------

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        playerShooting = GetComponent<PlayerShooting>();

        playerRigidbody = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
    }

    private void Start()
    {
        if (!healthInitialized)
        {
            CharacterType character =
                CharacterManager.GetCharacter(photonView.Owner);

            InitializeCharacterHealth(
                CharacterManager.GetMaxHealth(character)
            );
        }

        if (healthSlider != null &&
            healthSlider.fillRect != null)
        {
            healthBarFill =
                healthSlider.fillRect.GetComponent<Image>();

            if (healthBarFill != null)
            {
                originalFillColor = healthBarFill.color;
            }
        }

        Debug.Log(
            photonView.Owner.NickName +
            " has " + currentHealth + " health."
        );
    }

    public void InitializeCharacterHealth(int newMaxHealth)
    {
        if (healthInitialized)
            return;

        maxHealth = newMaxHealth;
        currentHealth = maxHealth;

        isDead = false;
        healthInitialized = true;

        UpdateHealthBarDisplay(currentHealth);
    }

    // --------------------------------------------------
    // Damage and Health Synchronization
    // --------------------------------------------------

    [PunRPC]
    public void TakeDamage(int damage)
    {
        if (HasMatchEnded)
            return;

        if (!photonView.IsMine)
            return;

        if (isDead || isSpawnProtected)
            return;

        if (damage <= 0)
            return;

        currentHealth = Mathf.Max(
            0,
            currentHealth - damage
        );

        Debug.Log(
            photonView.Owner.NickName +
            " health: " + currentHealth
        );

        photonView.RPC(
            nameof(UpdateHealthBar),
            RpcTarget.AllViaServer,
            currentHealth
        );

        if (currentHealth <= 0)
        {
            isDead = true;

            photonView.RPC(
                nameof(Die),
                RpcTarget.AllViaServer,
                photonView.OwnerActorNr
            );
        }
    }

    [PunRPC]
    public void UpdateHealthBar(int health)
    {
        if (HasMatchEnded)
            return;

        // The owner already has the authoritative health value.
        if (!photonView.IsMine)
        {
            currentHealth = health;
        }

        UpdateHealthBarDisplay(health);

        FlashHealthBar();
    }

    // --------------------------------------------------
    // Player Elimination
    // --------------------------------------------------

    [PunRPC]
    public void Die(int actorNumber)
    {
        if (HasMatchEnded)
            return;

        if (photonView.OwnerActorNr != actorNumber)
            return;

        isDead = true;
        isSpawnProtected = false;

        currentHealth = 0;

        UpdateHealthBarDisplay(currentHealth);

        SetPlayerControls(false, false);
        SetPlayerVisible(false);

        if (playerRigidbody != null)
        {
            playerRigidbody.linearVelocity = Vector2.zero;
            playerRigidbody.angularVelocity = 0f;
            playerRigidbody.simulated = false;
        }

        if (playerCollider != null)
        {
            playerCollider.enabled = false;
        }

        StopDamageFlash();

        Debug.Log(
            photonView.Owner.NickName +
            " has been eliminated!"
        );

        // Only the owner controls the respawn countdown.
        if (photonView.IsMine &&
            respawnCoroutine == null)
        {
            respawnCoroutine =
                StartCoroutine(RespawnCountdown());
        }
    }

    // --------------------------------------------------
    // Respawn Countdown
    // --------------------------------------------------

    private IEnumerator RespawnCountdown()
    {
        float respawnEndTime =
            Time.time + RespawnManager.RespawnDelay;

        if (RespawnUI.Instance != null)
        {
            RespawnUI.Instance.ShowRespawn(
                RespawnManager.RespawnDelay
            );
        }

        while (Time.time < respawnEndTime)
        {
            float remainingTime =
                respawnEndTime - Time.time;

            if (RespawnUI.Instance != null)
            {
                RespawnUI.Instance.UpdateCountdown(
                    remainingTime
                );
            }

            yield return null;
        }

        // Do not respawn if the match has ended.
        if (HasMatchEnded)
        {
            respawnCoroutine = null;

            if (RespawnUI.Instance != null)
            {
                RespawnUI.Instance.HideRespawn();
            }

            yield break;
        }

        if (!PhotonNetwork.InRoom ||
            TeamSpawnManager.Instance == null)
        {
            Debug.LogError(
                "Unable to respawn player."
            );

            respawnCoroutine = null;

            yield break;
        }

        Vector3 spawnPosition =
            TeamSpawnManager.Instance.GetSpawnPosition(
                photonView.Owner
            );

        photonView.RPC(
            nameof(RespawnPlayer),
            RpcTarget.AllViaServer,
            spawnPosition
        );

        respawnCoroutine = null;
    }

    // --------------------------------------------------
    // Player Respawning
    // --------------------------------------------------

    [PunRPC]
    public void RespawnPlayer(Vector3 spawnPosition)
    {
        if (HasMatchEnded)
            return;

        // Move the existing player to its team spawn.
        transform.position = spawnPosition;

        if (playerRigidbody != null)
        {
            playerRigidbody.position =
                (Vector2)spawnPosition;

            playerRigidbody.linearVelocity = Vector2.zero;
            playerRigidbody.angularVelocity = 0f;
            playerRigidbody.simulated = true;
        }

        // Restore character-specific health.
        currentHealth = maxHealth;

        isDead = false;
        isSpawnProtected = true;

        StopDamageFlash();

        UpdateHealthBarDisplay(currentHealth);

        if (playerCollider != null)
        {
            playerCollider.enabled = true;
        }

        SetPlayerVisible(true);

        // Movement is enabled, but shooting is disabled
        // during spawn protection.
        SetPlayerControls(true, false);

        if (photonView.IsMine)
        {
            if (RespawnUI.Instance != null)
            {
                RespawnUI.Instance.HideRespawn();
            }

            StartCoroutine(SpawnProtectionCountdown());
        }

        if (protectionFlashCoroutine != null)
        {
            StopCoroutine(protectionFlashCoroutine);
        }

        protectionFlashCoroutine =
            StartCoroutine(FlashSpawnProtection());

        Debug.Log(
            photonView.Owner.NickName +
            " respawned with " +
            currentHealth + " health."
        );
    }

    // --------------------------------------------------
    // Spawn Protection
    // --------------------------------------------------

    private IEnumerator SpawnProtectionCountdown()
    {
        yield return new WaitForSeconds(
            RespawnManager.SpawnProtectionDuration
        );

        if (!HasMatchEnded &&
            !isDead &&
            PhotonNetwork.InRoom)
        {
            photonView.RPC(
                nameof(EndSpawnProtection),
                RpcTarget.AllViaServer
            );
        }
    }

    [PunRPC]
    public void EndSpawnProtection()
    {
        if (HasMatchEnded)
            return;

        isSpawnProtected = false;

        if (protectionFlashCoroutine != null)
        {
            StopCoroutine(protectionFlashCoroutine);
            protectionFlashCoroutine = null;
        }

        if (bodySprite != null)
        {
            bodySprite.enabled = !isDead;
        }

        if (!isDead)
        {
            SetPlayerControls(true, true);
        }

        Debug.Log(
            photonView.Owner.NickName +
            " spawn protection ended."
        );
    }

    private IEnumerator FlashSpawnProtection()
    {
        while (isSpawnProtected && !isDead)
        {
            if (bodySprite != null)
            {
                bodySprite.enabled = false;
            }

            yield return new WaitForSeconds(0.15f);

            if (bodySprite != null)
            {
                bodySprite.enabled = true;
            }

            yield return new WaitForSeconds(0.15f);
        }

        if (bodySprite != null)
        {
            bodySprite.enabled = !isDead;
        }

        protectionFlashCoroutine = null;
    }

    // --------------------------------------------------
    // Match Completion
    // --------------------------------------------------

    public void FreezeForMatchEnd()
    {
        if (matchEnded)
            return;

        matchEnded = true;

        // Cancel all pending respawn and protection timers.
        StopAllCoroutines();

        respawnCoroutine = null;
        protectionFlashCoroutine = null;
        damageFlashCoroutine = null;

        isSpawnProtected = false;

        StopDamageFlash();

        // Disable movement and shooting.
        SetPlayerControls(false, false);

        // Stop all remaining player movement.
        if (playerRigidbody != null)
        {
            playerRigidbody.linearVelocity = Vector2.zero;
            playerRigidbody.angularVelocity = 0f;
            playerRigidbody.simulated = false;
        }

        // Disable player collisions.
        if (playerCollider != null)
        {
            playerCollider.enabled = false;
        }

        // Keep surviving players visible.
        // Eliminated players remain hidden.
        SetPlayerVisible(!isDead);

        // Hide the local player's respawn countdown.
        if (photonView.IsMine &&
            RespawnUI.Instance != null)
        {
            RespawnUI.Instance.HideRespawn();
        }

        Debug.Log(
            photonView.Owner.NickName +
            " frozen because the match ended."
        );
    }

    // --------------------------------------------------
    // Player Controls
    // --------------------------------------------------

    private void SetPlayerControls(
        bool movementEnabled,
        bool shootingEnabled)
    {
        if (playerMovement != null)
        {
            playerMovement.enabled = movementEnabled;
        }

        if (playerShooting != null)
        {
            playerShooting.enabled = shootingEnabled;
        }
    }

    // --------------------------------------------------
    // Player Visibility
    // --------------------------------------------------

    private void SetPlayerVisible(bool visible)
    {
        if (bodySprite != null)
        {
            bodySprite.enabled = visible;
        }

        if (healthBarCanvas != null)
        {
            healthBarCanvas.SetActive(visible);
        }
    }

    // --------------------------------------------------
    // Health Bar Display
    // --------------------------------------------------

    private void UpdateHealthBarDisplay(int health)
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = health;
        }
    }

    // --------------------------------------------------
    // Health Bar Damage Flash
    // --------------------------------------------------

    private void StopDamageFlash()
    {
        if (damageFlashCoroutine != null)
        {
            StopCoroutine(damageFlashCoroutine);
            damageFlashCoroutine = null;
        }

        if (healthBarFill != null)
        {
            healthBarFill.color = originalFillColor;
        }
    }

    private void FlashHealthBar()
    {
        if (healthBarFill == null)
            return;

        StopDamageFlash();

        damageFlashCoroutine =
            StartCoroutine(DamageFlash());
    }

    private IEnumerator DamageFlash()
    {
        for (int i = 0; i < 2; i++)
        {
            healthBarFill.color = Color.red;

            yield return new WaitForSeconds(0.12f);

            healthBarFill.color = originalFillColor;

            yield return new WaitForSeconds(0.12f);
        }

        healthBarFill.color = originalFillColor;

        damageFlashCoroutine = null;
    }
}
