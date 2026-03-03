using UnityEngine;
using Photon.Pun;
using Hashtable = ExitGames.Client.Photon.Hashtable; 

public class TeamSelectionManager : MonoBehaviour
{
    public void OnJoinTeamA()
    {
        SetTeamAndLoadGame("TeamA");
    }

    public void OnJoinTeamB()
    {
        SetTeamAndLoadGame("TeamB");
    }

    private void SetTeamAndLoadGame(string teamName)
    {
        Hashtable hash = new Hashtable();
        hash.Add("Team", teamName);
        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
        PhotonNetwork.LoadLevel("Game"); 
    }
}