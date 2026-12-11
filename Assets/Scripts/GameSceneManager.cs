using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class GameSceneManager : MonoBehaviourPunCallbacks
{
    public static GameSceneManager Instance;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;
    public TMP_Text winnerText;
    public Button restartButton;

    [Header("Final Scores")]
    public TMP_Text redFinalScoreText;
    public TMP_Text blueFinalScoreText;
    public TMP_Text restartStatusText;

    [Header("Lobby Button")]
    public Button returnToLobbyButton;

    public bool IsMatchOver { get; private set; }

    private bool restartRequested;
    private bool isLeavingRoom;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Start()
    {
        PhotonNetwork.AutomaticallySyncScene = true;

        gameOverPanel.SetActive(false);

        restartButton.interactable = false;

        if (!PhotonNetwork.InRoom)
            return;

        if (TeamSpawnManager.Instance == null)
        {
            Debug.LogError(
                "TeamSpawnManager is missing from GameScene!"
            );

            return;
        }

        Vector3 spawnPosition =
            TeamSpawnManager.Instance.GetSpawnPosition(
                PhotonNetwork.LocalPlayer
            );

        PhotonNetwork.Instantiate(
            "Player",
            spawnPosition,
            Quaternion.identity
        );

        Debug.Log(
            "Spawned " +
            PhotonNetwork.LocalPlayer.NickName +
            " on " +
            TeamManager.GetTeamName(
                TeamManager.GetTeam(
                    PhotonNetwork.LocalPlayer
                )
            ) +
            " at " + spawnPosition
        );
    }

    void Update()
    {
        if (IsMatchOver || isLeavingRoom)
            return;

        if (HillManager.Instance == null)
            return;

        if (HillManager.Instance.IsMatchFinished)
        {
            FinishMatch();
        }
    }

    private void FinishMatch()
    {
        if (IsMatchOver)
            return;

        IsMatchOver = true;

        HillManager hill = HillManager.Instance;

        PlayerHealth[] players =
            FindObjectsByType<PlayerHealth>(
                FindObjectsSortMode.None
            );

        foreach (PlayerHealth player in players)
        {
            player.FreezeForMatchEnd();
        }

        if (RespawnUI.Instance != null)
        {
            RespawnUI.Instance.HideRespawn();
        }

        string winningTeamName =
            hill.WinningTeam == TeamManager.RedTeam
                ? "RED TEAM"
                : "BLUE TEAM";

        winnerText.text =
            winningTeamName + " WINS!";

        winnerText.color =
            TeamManager.GetTeamColor(
                hill.WinningTeam
            );

        redFinalScoreText.text =
            hill.RedScore.ToString();

        blueFinalScoreText.text =
            hill.BlueScore.ToString();

        gameOverPanel.SetActive(true);

        UpdateRestartPermissions();

        Debug.Log(
            winningTeamName +
            " won the match! Final score: " +
            hill.RedScore + " - " +
            hill.BlueScore
        );
    }

    private void UpdateRestartPermissions()
    {
        bool canRestart =
            IsMatchOver &&
            PhotonNetwork.IsMasterClient &&
            !restartRequested &&
            !isLeavingRoom;

        restartButton.interactable = canRestart;

        if (restartStatusText != null)
        {
            restartStatusText.text =
                PhotonNetwork.IsMasterClient
                    ? "You can restart the match."
                    : "Waiting for the host to restart.";
        }
    }

    public override void OnMasterClientSwitched(
        Player newMasterClient)
    {
        UpdateRestartPermissions();
    }

    public void RestartGame()
    {
        if (!PhotonNetwork.IsMasterClient ||
            !PhotonNetwork.InRoom ||
            !IsMatchOver ||
            restartRequested ||
            isLeavingRoom)
        {
            return;
        }

        int redPlayers =
            TeamManager.CountTeamPlayers(
                TeamManager.RedTeam
            );

        int bluePlayers =
            TeamManager.CountTeamPlayers(
                TeamManager.BlueTeam
            );

        if (redPlayers == 0 ||
            bluePlayers == 0 ||
            redPlayers != bluePlayers)
        {
            restartStatusText.text =
                "Cannot restart: teams are unbalanced.";

            return;
        }

        restartRequested = true;

        restartButton.interactable = false;
        returnToLobbyButton.interactable = false;

        restartStatusText.text =
            "Preparing next match...";

        // Clear the previous match's synchronized state.
        Hashtable resetProperties = new Hashtable
        {
            { "HillState", null }
        };

        bool requestSent =
            PhotonNetwork.CurrentRoom.SetCustomProperties(
                resetProperties
            );

        if (!requestSent)
        {
            restartRequested = false;

            returnToLobbyButton.interactable = true;

            UpdateRestartPermissions();

            restartStatusText.text =
                "Restart failed. Please try again.";
        }
    }

    public override void OnRoomPropertiesUpdate(
        Hashtable propertiesThatChanged)
    {
        if (!restartRequested ||
            !PhotonNetwork.IsMasterClient)
        {
            return;
        }

        if (!propertiesThatChanged.ContainsKey(
            "HillState"))
        {
            return;
        }

        if (PhotonNetwork.CurrentRoom.CustomProperties
            .TryGetValue("HillState", out object state) &&
            state != null)
        {
            return;
        }

        Debug.Log(
            "Previous hill state cleared. Restarting."
        );

        // Remove the old networked players and bullets.
        PhotonNetwork.DestroyAll();

        photonView.RPC(
            nameof(ReloadGameScene),
            RpcTarget.AllViaServer
        );
    }

    [PunRPC]
    public void ReloadGameScene(
        PhotonMessageInfo info)
    {
        if (info.Sender !=
            PhotonNetwork.MasterClient)
        {
            return;
        }

        Debug.Log(
            "Reload command received by Actor: " +
            PhotonNetwork.LocalPlayer.ActorNumber
        );

        PhotonNetwork.LoadLevel("GameScene");
    }

    public void ReturnToLobby()
    {
        if (isLeavingRoom || restartRequested)
            return;

        isLeavingRoom = true;

        restartButton.interactable = false;
        returnToLobbyButton.interactable = false;

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
        else
        {
            SceneManager.LoadScene("LobbyScene");
        }
    }

    public override void OnLeftRoom()
    {
        SceneManager.LoadScene("LobbyScene");
    }
}