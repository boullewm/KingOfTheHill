using System.Collections;
using UnityEngine;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class CharacterSelectionUI : MonoBehaviourPunCallbacks
{
    public TMP_Dropdown characterDropdown;
    public TMP_Text characterStatsText;
    public TMP_Text characterDescriptionText;

    private bool initialized = false;

    void Start()
    {
        Debug.Log("CharacterSelectionUI started.");

        characterDropdown.interactable = false;

        characterDropdown.onValueChanged.AddListener(
            OnCharacterChanged
        );

        Debug.Log("Character dropdown listener registered.");

        StartCoroutine(InitializeWhenReady());
    }

    private IEnumerator InitializeWhenReady()
    {
        yield return new WaitUntil(() =>
            PhotonNetwork.InRoom &&
            PhotonNetwork.LocalPlayer != null
        );

        CharacterType selectedCharacter =
            CharacterManager.GetCharacter(
                PhotonNetwork.LocalPlayer
            );

        characterDropdown.SetValueWithoutNotify(
            (int)selectedCharacter
        );

        UpdateCharacterDisplay(selectedCharacter);

        initialized = true;

        CharacterManager.SetCharacter(selectedCharacter);

        characterDropdown.interactable = true;

        Debug.Log(
            "Character selection initialized for: " +
            PhotonNetwork.LocalPlayer.NickName +
            " | Master Client: " +
            PhotonNetwork.IsMasterClient
        );
    }

    public void OnCharacterChanged(int characterIndex)
    {
        Debug.Log(
            "OnCharacterChanged called. Index: " +
            characterIndex +
            " | InRoom: " +
            PhotonNetwork.InRoom
        );

        if (!initialized || !PhotonNetwork.InRoom)
            return;

        if (characterIndex < 0 || characterIndex > 2)
            return;

        CharacterType selectedCharacter =
            (CharacterType)characterIndex;

        CharacterManager.SetCharacter(selectedCharacter);

        UpdateCharacterDisplay(selectedCharacter);

        Debug.Log(
            PhotonNetwork.LocalPlayer.NickName +
            " selected " +
            CharacterManager.GetCharacterName(
                selectedCharacter
            )
        );
    }

    private void UpdateCharacterDisplay(
        CharacterType character)
    {
        string weapon =
            CharacterManager.GetWeaponName(character);

        int health =
            CharacterManager.GetMaxHealth(character);

        float speed =
            CharacterManager.GetMovementSpeed(character);

        characterStatsText.text =
            "Weapon: " + weapon +
            "\nHealth: " + health +
            " | Speed: " + speed;

        characterDescriptionText.text =
            CharacterManager.GetDescription(character);
    }

    public override void OnPlayerPropertiesUpdate(
        Player targetPlayer,
        Hashtable changedProps)
    {
        if (!initialized)
            return;

        if (targetPlayer != PhotonNetwork.LocalPlayer)
            return;

        if (!changedProps.ContainsKey(
            CharacterManager.CharacterKey))
        {
            return;
        }

        CharacterType character =
            CharacterManager.GetCharacter(targetPlayer);

        characterDropdown.SetValueWithoutNotify(
            (int)character
        );

        UpdateCharacterDisplay(character);
    }

    void OnDestroy()
    {
        if (characterDropdown != null)
        {
            characterDropdown.onValueChanged.RemoveListener(
                OnCharacterChanged
            );
        }
    }
}