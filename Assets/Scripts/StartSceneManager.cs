
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Photon.Pun;

public class StartSceneManager : MonoBehaviourPunCallbacks
{
    public TMP_Text connectionStatusText;
    public Button continueButton;

    void Awake()
    {
        PhotonNetwork.AutomaticallySyncScene = true;

        Debug.Log("Automatic scene synchronization enabled.");
    }

    void Start()
    {
        continueButton.interactable = false;

        connectionStatusText.text = "Connecting to Photon...";

        PhotonNetwork.ConnectUsingSettings();
    }

    public override void OnConnectedToMaster()
    {
        connectionStatusText.text = "Connected to Photon!";

        continueButton.interactable = true;

        Debug.Log("Successfully connected to Photon.");
        Debug.Log("Automatic Scene Sync: " +
            PhotonNetwork.AutomaticallySyncScene);
    }

    public override void OnDisconnected(
        Photon.Realtime.DisconnectCause cause)
    {
        connectionStatusText.text = "Disconnected: " + cause;

        continueButton.interactable = false;

        Debug.LogWarning("Disconnected from Photon: " + cause);
    }

    public void EnterLobby()
    {
        if (PhotonNetwork.IsConnectedAndReady)
        {
            SceneManager.LoadScene("LobbyScene");
        }
    }
}
