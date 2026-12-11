
using UnityEngine;
using UnityEngine.EventSystems;
using Photon.Pun;

public class PlayerShooting : MonoBehaviourPun
{
    public float bulletOffset = 0.7f;

    private Vector2 lastDirection = Vector2.right;

    private WeaponType currentWeapon;
    private float nextFireTime = 0f;

    private Camera mainCamera;

    private void Start()
    {
        mainCamera = Camera.main;

        CharacterType character =
            CharacterManager.GetCharacter(photonView.Owner);

        currentWeapon = WeaponManager.GetWeapon(character);

        Debug.Log(
            photonView.Owner.NickName +
            " equipped " +
            currentWeapon
        );
    }

    private void Update()
    {
        if (!photonView.IsMine)
            return;

        // Prevent shooting while typing in chat.
        if (ChatManager.Instance != null &&
            ChatManager.Instance.IsTyping)
        {
            return;
        }

        // Prevent shooting when clicking UI elements.
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        UpdateAimDirection();

        bool wantsToShoot;

        // Assault rifle supports automatic firing.
        if (currentWeapon == WeaponType.Rifle)
        {
            wantsToShoot = Input.GetMouseButton(0);
        }
        else
        {
            // Shotgun and sniper require individual clicks.
            wantsToShoot = Input.GetMouseButtonDown(0);
        }

        if (wantsToShoot && Time.time >= nextFireTime)
        {
            Shoot();

            nextFireTime =
                Time.time +
                WeaponManager.GetFireCooldown(currentWeapon);
        }
    }

    private void UpdateAimDirection()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera == null)
            return;

        Vector3 mousePosition =
            mainCamera.ScreenToWorldPoint(Input.mousePosition);

        Vector2 aimDirection =
            (Vector2)mousePosition -
            (Vector2)transform.position;

        if (aimDirection.sqrMagnitude > 0.001f)
        {
            lastDirection = aimDirection.normalized;
        }
    }

    private void Shoot()
    {
        int projectileCount =
            WeaponManager.GetProjectileCount(currentWeapon);

        float spreadAngle =
            WeaponManager.GetSpreadAngle(currentWeapon);

        for (int i = 0; i < projectileCount; i++)
        {
            float angle = 0f;

            if (projectileCount > 1)
            {
                angle = Mathf.Lerp(
                    -spreadAngle / 2f,
                    spreadAngle / 2f,
                    (float)i / (projectileCount - 1)
                );
            }

            Vector2 projectileDirection =
                Quaternion.Euler(0f, 0f, angle) *
                lastDirection;

            SpawnProjectile(projectileDirection);
        }
    }

    private void SpawnProjectile(Vector2 direction)
    {
        if (!PhotonNetwork.InRoom)
            return;

        CharacterType character =
            CharacterManager.GetCharacter(photonView.Owner);

        float characterScale =
            CharacterManager.GetCharacterScale(character);

        float adjustedOffset =
            bulletOffset * characterScale;

        Vector2 spawnPosition =
            (Vector2)transform.position +
            direction * adjustedOffset;

        // Prevent bullets from spawning through walls.
        RaycastHit2D wallHit = Physics2D.Linecast(
            transform.position,
            spawnPosition,
            LayerMask.GetMask("Environment")
        );

        if (wallHit.collider != null)
        {
            return;
        }

        // Send projectile direction and weapon type
        // to every connected client.
        object[] projectileData =
        {
            direction.x,
            direction.y,
            (int)currentWeapon
        };

        PhotonNetwork.Instantiate(
            "Bullet",
            spawnPosition,
            Quaternion.identity,
            0,
            projectileData
        );
    }
}
