using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using System.Text;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class RoomTeamUI : MonoBehaviourPunCallbacks
{
    [Header("Team UI")]
    public TMP_Text redTeamList;
    public TMP_Text blueTeamList;
    public TMP_Text matchStatusText;

    [Header("Room Controls")]
    public Button startGameButton;

    private void Start()
    {
        if (!PhotonNetwork.InRoom)
            return;

        if (PhotonNetwork.IsMasterClient)
        {
            TeamManager.AssignTeams();
        }

        RefreshUI();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            TeamManager.AssignTeams();
        }

        RefreshUI();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            TeamManager.AssignTeams();
        }

        RefreshUI();
    }

    public override void OnPlayerPropertiesUpdate(
        Player targetPlayer,
        Hashtable changedProps)
    {
        if (changedProps.ContainsKey(
            CharacterManager.CharacterKey))
        {
            Debug.Log(
                "Character property updated: " +
                targetPlayer.NickName +
                " -> " +
                CharacterManager.GetCharacterName(
                    CharacterManager.GetCharacter(targetPlayer)
                )
            );
        }

        RefreshUI();
    }

    public override void OnMasterClientSwitched(
        Player newMasterClient)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            TeamManager.AssignTeams();
        }

        RefreshUI();
    }

    public static bool CanStartMatch()
    {
        if (!PhotonNetwork.InRoom)
            return false;

        int redCount = TeamManager.CountTeamPlayers(
            TeamManager.RedTeam);

        int blueCount = TeamManager.CountTeamPlayers(
            TeamManager.BlueTeam);

        int teamSize = TeamManager.GetTeamSize();

        return redCount > 0 &&
               blueCount > 0 &&
               redCount == blueCount &&
               redCount <= teamSize &&
               redCount + blueCount ==
                   PhotonNetwork.CurrentRoom.PlayerCount;
    }

    private void LateUpdate()
    {
        UpdateStartButton();
    }

    private void UpdateStartButton()
    {
        if (startGameButton != null)
        {
            startGameButton.interactable =
                PhotonNetwork.IsMasterClient &&
                CanStartMatch();
        }
    }

    private string GetPlayerDisplayName(Player player)
    {
        string playerName = player.NickName;

        if (string.IsNullOrEmpty(playerName))
        {
            playerName = "Player " + player.ActorNumber;
        }

        if (player.IsMasterClient)
        {
            playerName += " (Host)";
        }

        CharacterType character =
            CharacterManager.GetCharacter(player);

        string characterName =
            CharacterManager.GetCharacterName(character);

        return playerName + " - " + characterName;
    }

    private void RefreshUI()
    {
        if (!PhotonNetwork.InRoom)
            return;

        StringBuilder red = new StringBuilder();
        StringBuilder blue = new StringBuilder();

        int redCount = 0;
        int blueCount = 0;

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            int team = TeamManager.GetTeam(player);

            string displayName =
                GetPlayerDisplayName(player);

            if (team == TeamManager.RedTeam)
            {
                red.AppendLine(displayName);
                redCount++;
            }
            else if (team == TeamManager.BlueTeam)
            {
                blue.AppendLine(displayName);
                blueCount++;
            }
        }

        int teamSize = TeamManager.GetTeamSize();

        for (int i = redCount; i < teamSize; i++)
        {
            red.AppendLine("Empty slot");
        }

        for (int i = blueCount; i < teamSize; i++)
        {
            blue.AppendLine("Empty slot");
        }

        redTeamList.text = red.ToString();
        blueTeamList.text = blue.ToString();

        int currentPlayers =
            PhotonNetwork.CurrentRoom.PlayerCount;

        int maxPlayers =
            PhotonNetwork.CurrentRoom.MaxPlayers;

        if (CanStartMatch())
        {
            matchStatusText.text =
                $"Ready to start - {currentPlayers}/{maxPlayers} players";
        }
        else
        {
            matchStatusText.text =
                $"Waiting for balanced teams - {currentPlayers}/{maxPlayers} players";
        }

        UpdateStartButton();
    }
}