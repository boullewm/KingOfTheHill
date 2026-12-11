using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using System;

public class TeamSpawnManager : MonoBehaviour
{
    public static TeamSpawnManager Instance { get; private set; }

    [Header("Red Team Spawn Points")]
    public Transform[] redSpawnPoints;

    [Header("Blue Team Spawn Points")]
    public Transform[] blueSpawnPoints;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public Vector3 GetSpawnPosition(Player player)
    {
        int team = TeamManager.GetTeam(player);

        if (team == TeamManager.NoTeam)
        {
            Debug.LogError("Player has no assigned team.");
            return Vector3.zero;
        }

        Transform[] spawnPoints =
            team == TeamManager.RedTeam
                ? redSpawnPoints
                : blueSpawnPoints;

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("No team spawn points assigned.");
            return Vector3.zero;
        }

        Player[] players = PhotonNetwork.PlayerList;

        Array.Sort(players, (a, b) =>
            a.ActorNumber.CompareTo(b.ActorNumber));

        int teamIndex = 0;

        foreach (Player otherPlayer in players)
        {
            if (otherPlayer.ActorNumber == player.ActorNumber)
            {
                break;
            }

            if (TeamManager.GetTeam(otherPlayer) == team)
            {
                teamIndex++;
            }
        }

        int spawnIndex = teamIndex % spawnPoints.Length;

        if (spawnPoints[spawnIndex] == null)
        {
            Debug.LogError("Spawn point is not assigned.");
            return Vector3.zero;
        }

        return spawnPoints[spawnIndex].position;
    }
}