using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public static class TeamManager
{
    public const string TeamKey = "Team";
    public const string TeamSizeKey = "TeamSize";

    public const int NoTeam = 0;
    public const int RedTeam = 1;
    public const int BlueTeam = 2;

    public static int GetTeam(Player player)
    {
        if (player != null &&
            player.CustomProperties.TryGetValue(
                TeamKey, out object value) &&
            value is int team)
        {
            return team;
        }

        return NoTeam;
    }

    public static string GetTeamName(int team)
    {
        switch (team)
        {
            case RedTeam:
                return "Red Team";

            case BlueTeam:
                return "Blue Team";

            default:
                return "Unassigned";
        }
    }

    public static Color GetTeamColor(int team)
    {
        switch (team)
        {
            case RedTeam:
                return new Color(0.91f, 0.29f, 0.29f);

            case BlueTeam:
                return new Color(0.26f, 0.53f, 0.96f);

            default:
                return Color.white;
        }
    }

    public static int GetTeamSize()
    {
        if (PhotonNetwork.CurrentRoom != null &&
            PhotonNetwork.CurrentRoom.CustomProperties
                .TryGetValue(TeamSizeKey, out object value) &&
            value is int size)
        {
            return Mathf.Clamp(size, 1, 4);
        }

        return 1;
    }

    public static int CountTeamPlayers(int team)
    {
        int count = 0;

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            if (GetTeam(player) == team)
            {
                count++;
            }
        }

        return count;
    }

    public static void SetTeam(Player player, int team)
    {
        if (!PhotonNetwork.IsMasterClient ||
            player == null)
        {
            return;
        }

        Hashtable properties = new Hashtable
        {
            { TeamKey, team }
        };

        player.SetCustomProperties(properties);
    }

    public static void AssignTeams()
    {
        if (!PhotonNetwork.IsMasterClient ||
            !PhotonNetwork.InRoom)
        {
            return;
        }

        Player[] players = PhotonNetwork.PlayerList;

        System.Array.Sort(players, (a, b) =>
            a.ActorNumber.CompareTo(b.ActorNumber));

        int redCount = 0;
        int blueCount = 0;
        int teamSize = GetTeamSize();

        foreach (Player player in players)
        {
            if (redCount <= blueCount &&
                redCount < teamSize)
            {
                SetTeam(player, RedTeam);
                redCount++;
            }
            else if (blueCount < teamSize)
            {
                SetTeam(player, BlueTeam);
                blueCount++;
            }
            else if (redCount < teamSize)
            {
                SetTeam(player, RedTeam);
                redCount++;
            }
            else
            {
                SetTeam(player, NoTeam);
            }
        }
    }
}