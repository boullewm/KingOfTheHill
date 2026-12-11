
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class LobbySceneManager : MonoBehaviourPunCallbacks
{
    public TMP_InputField playerNameInput;
    public TMP_InputField roomNameInput;
    public TMP_Text roomListText;
    [SerializeField] private TMP_Dropdown teamSizeDropdown;
    private bool refreshingLobby = false;

    private List<RoomInfo> cachedRoomList = new List<RoomInfo>();

    void Awake()
    {
        PhotonNetwork.AutomaticallySyncScene = true;
    }
    void Start()
    {
        roomListText.text = "Connecting to lobby...";

        if (PhotonNetwork.InLobby)
        {
            UpdateRoomListDisplay();
        }
        else if (PhotonNetwork.NetworkClientState ==
                 ClientState.ConnectedToMasterServer)
        {
            PhotonNetwork.JoinLobby();
        }
        else if (PhotonNetwork.NetworkClientState ==
                 ClientState.Disconnected ||
                 PhotonNetwork.NetworkClientState ==
                 ClientState.PeerCreated)
        {
            PhotonNetwork.ConnectUsingSettings();
        }
    }

    public void RefreshRooms()
    {
        if (refreshingLobby)
            return;

        if (!PhotonNetwork.InLobby)
        {
            roomListText.text = "Please wait for the lobby connection.";
            return;
        }

        refreshingLobby = true;

        cachedRoomList.Clear();

        roomListText.text = "Refreshing rooms...";

        if (!PhotonNetwork.LeaveLobby())
        {
            refreshingLobby = false;
            roomListText.text = "Unable to refresh rooms.";
        }
    }

    public override void OnLeftLobby()
    {
        cachedRoomList.Clear();

        if (refreshingLobby)
        {
            refreshingLobby = false;

            PhotonNetwork.JoinLobby(TypedLobby.Default);
        }
    }

    public override void OnConnectedToMaster()
    {
        Debug.Log("Connected to Master Server.");
        Debug.Log("Photon Region: " + PhotonNetwork.CloudRegion);
        Debug.Log("Photon Game Version: " + PhotonNetwork.GameVersion);
        Debug.Log("Photon App Version: " +
            PhotonNetwork.NetworkingClient.AppVersion);

        if (!PhotonNetwork.InLobby)
        {
            roomListText.text = "Joining lobby...";
            PhotonNetwork.JoinLobby(TypedLobby.Default);
        }
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        roomListText.text = "Disconnected: " + cause;
        refreshingLobby = false;
        Debug.LogWarning("Photon disconnected: " + cause);
    }

    public override void OnJoinedLobby()
    {
        cachedRoomList.Clear();

        roomListText.text = "Searching for available rooms...";

        Debug.Log("Successfully joined the Photon lobby.");
        Debug.Log("Photon Region: " + PhotonNetwork.CloudRegion);
        Debug.Log("Photon Game Version: " + PhotonNetwork.GameVersion);
        Debug.Log("Photon App Version: " +
            PhotonNetwork.NetworkingClient.AppVersion);
    }

    public void OnClickCreateRoom()
    {
        if (!PhotonNetwork.InLobby)
        {
            roomListText.text = "Please wait for the lobby connection.";
            return;
        }

        string playerName = playerNameInput.text.Trim();
        string roomName = roomNameInput.text.Trim();

        if (playerName == "" || roomName == "")
        {
            roomListText.text = "Enter a player name and room name.";
            return;
        }

        PhotonNetwork.NickName = playerName;

        int teamSize = teamSizeDropdown.value + 1;

        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = (byte)(teamSize * 2),
            IsOpen = true,
            IsVisible = true,

            CustomRoomProperties = new Hashtable
        {
            { TeamManager.TeamSizeKey, teamSize }
        },

            CustomRoomPropertiesForLobby = new string[]
            {
            TeamManager.TeamSizeKey
            }
        };

        PhotonNetwork.CreateRoom(roomName, roomOptions);
    }

    public void OnClickJoinRoom()
    {
        if (!PhotonNetwork.InLobby)
        {
            roomListText.text = "Please wait for the lobby connection.";
            return;
        }

        string playerName = playerNameInput.text.Trim();
        string roomName = roomNameInput.text.Trim();

        if (playerName == "" || roomName == "")
        {
            roomListText.text = "Enter a player name and room name.";
            return;
        }

        PhotonNetwork.NickName = playerName;

        PhotonNetwork.JoinRoom(roomName);
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        Debug.Log("Room list update received: " +
            roomList.Count + " entries.");

        foreach (RoomInfo room in roomList)
        {
            Debug.Log(
                "Room: " + room.Name +
                " | Players: " + room.PlayerCount +
                "/" + room.MaxPlayers +
                " | Open: " + room.IsOpen +
                " | Visible: " + room.IsVisible +
                " | Removed: " + room.RemovedFromList
            );

            int existingIndex = cachedRoomList.FindIndex(
                existingRoom => existingRoom.Name == room.Name
            );

            if (room.RemovedFromList ||
                !room.IsOpen ||
                !room.IsVisible)
            {
                if (existingIndex >= 0)
                {
                    cachedRoomList.RemoveAt(existingIndex);
                }
            }
            else
            {
                if (existingIndex >= 0)
                {
                    cachedRoomList[existingIndex] = room;
                }
                else
                {
                    cachedRoomList.Add(room);
                }
            }
        }

        UpdateRoomListDisplay();
    }

    private void UpdateRoomListDisplay()
    {
        if (cachedRoomList.Count == 0)
        {
            roomListText.text = "No available rooms.";
            return;
        }

        roomListText.text = "";

        foreach (RoomInfo room in cachedRoomList)
        {
            roomListText.text +=
                room.Name + " (" +
                room.PlayerCount + "/" +
                room.MaxPlayers + " players)\n\n";
        }
    }

    public override void OnJoinedRoom()
    {
        Debug.Log("Joined room: " + PhotonNetwork.CurrentRoom.Name);

        Debug.Log(
            $"Room capacity: {PhotonNetwork.CurrentRoom.MaxPlayers}, " +
            $"Team size: {TeamManager.GetTeamSize()}"
        );

        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.LoadLevel("RoomScene");
        }
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        roomListText.text = "Could not create room: " + message;
        Debug.LogWarning("Create room failed: " + message);
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        roomListText.text = "Could not join room: " + message;
        Debug.LogWarning("Join room failed: " + message);
    }
}
