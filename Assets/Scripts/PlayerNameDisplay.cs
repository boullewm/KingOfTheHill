
using UnityEngine;
using TMPro;
using Photon.Pun;

public class PlayerNameDisplay : MonoBehaviourPun
{
    public TMP_Text playerNameText;

    void Start()
    {
        if (photonView.Owner != null)
        {
            playerNameText.text = photonView.Owner.NickName;
        }
        else
        {
            playerNameText.text = "Player";
        }
    }
}
