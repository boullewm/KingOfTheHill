public static class WeaponManager
{
    public static WeaponType GetWeapon(CharacterType character)
    {
        switch (character)
        {
            case CharacterType.Heavy:
                return WeaponType.Shotgun;

            case CharacterType.Sniper:
                return WeaponType.SniperRifle;

            default:
                return WeaponType.Rifle;
        }
    }

    public static int GetDamage(WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.Shotgun:
                return 12;

            case WeaponType.SniperRifle:
                return 75;

            default:
                return 25;
        }
    }

    public static int GetProjectileCount(WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.Shotgun:
                return 5;

            default:
                return 1;
        }
    }

    public static float GetFireCooldown(WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.Shotgun:
                return 0.8f;

            case WeaponType.SniperRifle:
                return 1.5f;

            default:
                return 0.25f;
        }
    }

    public static float GetProjectileSpeed(WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.Shotgun:
                return 12f;

            case WeaponType.SniperRifle:
                return 30f;

            default:
                return 15f;
        }
    }

    public static float GetProjectileLifetime(WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.Shotgun:
                return 0.5f;

            case WeaponType.SniperRifle:
                return 2f;

            default:
                return 1.5f;
        }
    }

    public static float GetSpreadAngle(WeaponType weapon)
    {
        switch (weapon)
        {
            case WeaponType.Shotgun:
                return 30f;

            default:
                return 0f;
        }
    }
}