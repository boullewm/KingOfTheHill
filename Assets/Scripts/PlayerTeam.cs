using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class PlayerTeam : MonoBehaviourPunCallbacks
{
    [SerializeField] private SpriteRenderer playerSprite;

    public int Team
    {
        get
        {
            return TeamManager.GetTeam(photonView.Owner);
        }
    }

    private void Start()
    {
        if (playerSprite == null)
        {
            playerSprite = GetComponentInChildren<SpriteRenderer>();
        }

        ApplyTeamColor();
    }

    public void ApplyTeamColor()
    {
        if (playerSprite != null)
        {
            playerSprite.color =
                TeamManager.GetTeamColor(Team);
        }
    }

    public override void OnPlayerPropertiesUpdate(
        Player targetPlayer,
        Hashtable changedProps)
    {
        if (targetPlayer == photonView.Owner &&
            changedProps.ContainsKey(TeamManager.TeamKey))
        {
            ApplyTeamColor();
        }
    }

    public bool IsTeammate(PlayerTeam otherPlayer)
    {
        return otherPlayer != null &&
               Team != TeamManager.NoTeam &&
               Team == otherPlayer.Team;
    }
}