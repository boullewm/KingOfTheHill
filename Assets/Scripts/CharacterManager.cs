using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public static class CharacterManager
{
    public const string CharacterKey = "Character";

    public static void SetCharacter(CharacterType character)
    {
        if (!PhotonNetwork.InRoom)
            return;

        Hashtable properties = new Hashtable
        {
            { CharacterKey, (int)character }
        };

        PhotonNetwork.LocalPlayer.SetCustomProperties(
            properties
        );
    }

    public static CharacterType GetCharacter(Player player)
    {
        if (player != null &&
            player.CustomProperties.TryGetValue(
                CharacterKey,
                out object value
            ) &&
            value is int characterValue)
        {
            if (characterValue >= 0 &&
                characterValue <= 2)
            {
                return (CharacterType)characterValue;
            }
        }

        return CharacterType.Assault;
    }

    public static string GetCharacterName(
        CharacterType character)
    {
        switch (character)
        {
            case CharacterType.Heavy:
                return "Heavy";

            case CharacterType.Sniper:
                return "Sniper";

            default:
                return "Assault";
        }
    }

    public static string GetWeaponName(
        CharacterType character)
    {
        switch (character)
        {
            case CharacterType.Heavy:
                return "Shotgun";

            case CharacterType.Sniper:
                return "Sniper Rifle";

            default:
                return "Rifle";
        }
    }

    public static int GetMaxHealth(
        CharacterType character)
    {
        switch (character)
        {
            case CharacterType.Heavy:
                return 150;

            case CharacterType.Sniper:
                return 75;

            default:
                return 100;
        }
    }

    public static float GetMovementSpeed(
        CharacterType character)
    {
        switch (character)
        {
            case CharacterType.Heavy:
                return 3.5f;

            case CharacterType.Sniper:
                return 6f;

            default:
                return 5f;
        }
    }

    public static float GetCharacterScale(
        CharacterType character)
    {
        switch (character)
        {
            case CharacterType.Heavy:
                return 1.2f;

            case CharacterType.Sniper:
                return 0.85f;

            default:
                return 1f;
        }
    }

    public static string GetDescription(
        CharacterType character)
    {
        switch (character)
        {
            case CharacterType.Heavy:
                return "High health and close-range firepower. " +
                       "Ideal for defending the hill.";

            case CharacterType.Sniper:
                return "Low health but high mobility. " +
                       "Ideal for long-range support.";

            default:
                return "Balanced health, movement, and firepower. " +
                       "Effective in most situations.";
        }
    }
}