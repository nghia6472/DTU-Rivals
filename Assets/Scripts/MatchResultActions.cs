using UnityEngine;
using Photon.Pun;

public class MatchResultActions : MonoBehaviourPunCallbacks
{
    public void OnReturnButtonClicked()
    {
        ExitGames.Client.Photon.Hashtable hash = new ExitGames.Client.Photon.Hashtable();
        hash.Add("Team", ""); hash.Add("IsDead", false); hash.Add("RoundReady", 0);
        hash.Add("Kills", 0); hash.Add("Deaths", 0); hash.Add("Assists", 0);
        hash.Add("Damage", 0f); hash.Add("SavedArmor", 0); hash.Add("SavedPrimary", "");
        hash.Add("SavedSecondary", ""); hash.Add("Cash", 800);
        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

        if (PlayerPrefs.GetInt("RoomDisbanded", 0) == 1)
        {
            OnExitButtonClicked();
            return;
        }

        if (PhotonNetwork.IsMasterClient) PhotonNetwork.LoadLevel("MainMenu");
    }

    public void OnExitButtonClicked()
    {
        ExitGames.Client.Photon.Hashtable hash = new ExitGames.Client.Photon.Hashtable();
        hash.Add("Team", ""); hash.Add("IsDead", false);
        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
        PhotonNetwork.LeaveRoom();
    }

    public override void OnLeftRoom()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}