using UnityEngine;
using Photon.Pun;

public class BulletMovement : MonoBehaviourPun
{
    public float bulletSpeed = 10f;
    public float lifetime = 3f;
    public int damage = 25;

    [Header("Projectile Appearance")]
    [SerializeField] private SpriteRenderer bulletSprite;

    private Rigidbody2D rb;
    private Collider2D bulletCollider;

    private Vector2 direction;
    private WeaponType weaponType;

    private bool isDestroyed = false;

    private RaycastHit2D[] hitResults =
        new RaycastHit2D[32];

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        bulletCollider = GetComponent<Collider2D>();

        if (bulletSprite == null)
        {
            bulletSprite =
                GetComponentInChildren<SpriteRenderer>();
        }
    }

    void Start()
    {
        object[] data = photonView.InstantiationData;

        if (data != null && data.Length >= 3)
        {
            direction = new Vector2(
                (float)data[0],
                (float)data[1]
            ).normalized;

            weaponType = (WeaponType)(int)data[2];
        }
        else
        {
            Debug.LogWarning(
                "Bullet instantiation data is missing."
            );

            DestroyBullet();
            return;
        }

        ApplyWeaponStats();
        ApplyWeaponAppearance();

        rb.linearVelocity = direction * bulletSpeed;

        if (photonView.IsMine)
        {
            Invoke(nameof(DestroyBullet), lifetime);
        }
    }

    private void ApplyWeaponStats()
    {
        bulletSpeed =
            WeaponManager.GetProjectileSpeed(weaponType);

        lifetime =
            WeaponManager.GetProjectileLifetime(weaponType);

        damage =
            WeaponManager.GetDamage(weaponType);
    }

    private void ApplyWeaponAppearance()
    {
        if (bulletSprite == null)
            return;

        switch (weaponType)
        {
            case WeaponType.Shotgun:

                bulletSprite.color =
                    new Color(1f, 0.5f, 0.1f);

                break;

            case WeaponType.SniperRifle:

                bulletSprite.color =
                    new Color(0.3f, 0.9f, 1f);

                break;

            default:

                bulletSprite.color = Color.yellow;

                break;
        }
    }

    void FixedUpdate()
    {
        if (!photonView.IsMine || isDestroyed)
            return;

        if (bulletCollider == null)
            return;

        ContactFilter2D filter = new ContactFilter2D();

        filter.SetLayerMask(
            LayerMask.GetMask("Environment", "Player")
        );

        filter.useTriggers = true;

        float travelDistance =
            bulletSpeed * Time.fixedDeltaTime;

        int hitCount = bulletCollider.Cast(
            direction,
            filter,
            hitResults,
            travelDistance
        );

        Collider2D closestCollider = null;
        float closestDistance = float.PositiveInfinity;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hitCollider =
                hitResults[i].collider;

            if (hitCollider == null)
                continue;

            PlayerHealth playerHealth =
                hitCollider.GetComponentInParent<PlayerHealth>();

            // Ignore the shooter.
            if (playerHealth != null &&
                playerHealth.photonView.OwnerActorNr ==
                photonView.OwnerActorNr)
            {
                continue;
            }

            bool isEnvironment =
                hitCollider.gameObject.layer ==
                LayerMask.NameToLayer("Environment");

            if (!isEnvironment && playerHealth == null)
                continue;

            if (hitResults[i].distance < closestDistance)
            {
                closestDistance = hitResults[i].distance;
                closestCollider = hitCollider;
            }
        }

        if (closestCollider != null)
        {
            HandleCollision(closestCollider);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        HandleCollision(other);
    }

    private void HandleCollision(Collider2D other)
    {
        if (!photonView.IsMine || isDestroyed)
            return;

        // Destroy bullets that hit walls or cover.
        if (other.gameObject.layer ==
            LayerMask.NameToLayer("Environment"))
        {
            DestroyBullet();
            return;
        }

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
            return;

        // Prevent self-damage.
        if (playerHealth.photonView.OwnerActorNr ==
            photonView.OwnerActorNr)
        {
            return;
        }

        int shooterTeam =
            TeamManager.GetTeam(photonView.Owner);

        int targetTeam =
            TeamManager.GetTeam(playerHealth.photonView.Owner);

        // Prevent friendly fire.
        if (shooterTeam != TeamManager.NoTeam &&
            shooterTeam == targetTeam)
        {
            DestroyBullet();
            return;
        }

        // Damage enemy players.
        playerHealth.photonView.RPC(
            "TakeDamage",
            playerHealth.photonView.Owner,
            damage
        );

        DestroyBullet();
    }

    void DestroyBullet()
    {
        if (isDestroyed)
            return;

        if (photonView.IsMine && PhotonNetwork.InRoom)
        {
            isDestroyed = true;

            CancelInvoke(nameof(DestroyBullet));

            rb.linearVelocity = Vector2.zero;

            if (bulletCollider != null)
            {
                bulletCollider.enabled = false;
            }

            PhotonNetwork.Destroy(gameObject);
        }
    }
}