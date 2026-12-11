using UnityEngine;
using Photon.Pun;

public class PlayerCharacter : MonoBehaviourPun
{
    public CharacterType SelectedCharacter
    {
        get;
        private set;
    }

    [Header("Character Components")]
    [SerializeField] private SpriteRenderer playerSprite;

    private PlayerMovement playerMovement;
    private PlayerHealth playerHealth;
    private BoxCollider2D playerCollider;

    private Vector3 originalSpriteScale;
    private Vector2 originalColliderSize;

    void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        playerHealth = GetComponent<PlayerHealth>();
        playerCollider = GetComponent<BoxCollider2D>();

        if (playerSprite != null)
        {
            originalSpriteScale =
                playerSprite.transform.localScale;
        }

        if (playerCollider != null)
        {
            originalColliderSize = playerCollider.size;
        }
    }

    void Start()
    {
        SelectedCharacter =
            CharacterManager.GetCharacter(photonView.Owner);

        ApplyCharacterStats();
        ApplyCharacterAppearance();

        Debug.Log(
            photonView.Owner.NickName +
            " spawned as " +
            CharacterManager.GetCharacterName(
                SelectedCharacter
            ) +
            " | Health: " +
            CharacterManager.GetMaxHealth(
                SelectedCharacter
            ) +
            " | Speed: " +
            CharacterManager.GetMovementSpeed(
                SelectedCharacter
            )
        );
    }

    private void ApplyCharacterStats()
    {
        if (playerMovement != null)
        {
            playerMovement.moveSpeed =
                CharacterManager.GetMovementSpeed(
                    SelectedCharacter
                );
        }

        if (playerHealth != null)
        {
            playerHealth.InitializeCharacterHealth(
                CharacterManager.GetMaxHealth(
                    SelectedCharacter
                )
            );
        }
    }

    private void ApplyCharacterAppearance()
    {
        float characterScale =
            CharacterManager.GetCharacterScale(
                SelectedCharacter
            );

        // Scale the visible body.
        if (playerSprite != null &&
            playerSprite.transform != transform)
        {
            playerSprite.transform.localScale =
                originalSpriteScale * characterScale;
        }

        // Scale the physical collider.
        if (playerCollider != null)
        {
            playerCollider.size =
                originalColliderSize * characterScale;
        }
    }

    public string GetCharacterName()
    {
        return CharacterManager.GetCharacterName(
            SelectedCharacter
        );
    }

    public string GetWeaponName()
    {
        return CharacterManager.GetWeaponName(
            SelectedCharacter
        );
    }
}