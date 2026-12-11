using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Photon.Pun;
using Photon.Realtime;

public class RoomSceneManager : MonoBehaviourPunCallbacks
{
    public TMP_Text roomNameText;

    void Start()
    {
        if (PhotonNetwork.CurrentRoom == null)
        {
            SceneManager.LoadScene("LobbyScene");
            return;
        }

        PhotonNetwork.AutomaticallySyncScene = true;

        UpdateRoomName();
    }

    private void UpdateRoomName()
    {
        roomNameText.text =
            "Room: " + PhotonNetwork.CurrentRoom.Name;
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log(newPlayer.NickName + " joined the room.");
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log(otherPlayer.NickName + " left the room.");
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log(
            newMasterClient.NickName +
            " is now the Master Client."
        );
    }

    public void LeaveRoom()
    {
        if (PhotonNetwork.InRoom)
        {
            Debug.Log("Leaving room...");

            PhotonNetwork.LeaveRoom();
        }
    }

    public override void OnLeftRoom()
    {
        Debug.Log("Successfully left the room.");

        SceneManager.LoadScene("LobbyScene");
    }

    public void StartGame()
    {
        if (!PhotonNetwork.InRoom ||
            !PhotonNetwork.IsMasterClient)
        {
            return;
        }

        if (!RoomTeamUI.CanStartMatch())
        {
            Debug.Log("Both teams must have equal players.");
            return;
        }

        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;

        PhotonNetwork.AutomaticallySyncScene = true;

        PhotonNetwork.LoadLevel("GameScene");
    }
}