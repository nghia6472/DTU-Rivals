using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class GameManager : MonoBehaviourPunCallbacks
{
    [Header("Player Prefab")]
    [SerializeField] GameObject playerPrefab;

    [Header("Spawn Points")]
    [SerializeField] Transform spawnPointA;
    [SerializeField] Transform spawnPointB;

    [Header("UI & Camera")]
    [SerializeField] GameObject teamSelectionPanel;
    [SerializeField] GameObject sceneCamera; 

    [Header("Game Over UI")]
    [Tooltip("Kéo GameOverPanel vào đây")]
    [SerializeField] GameObject gameOverPanel;
    [Tooltip("Kéo cái Text bên trong GameOverPanel vào đây")]
    [SerializeField] TMP_Text gameOverText;

    void Start()
    {
        teamSelectionPanel.SetActive(true);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (sceneCamera != null) sceneCamera.SetActive(true);
    }

    public void OnJoinTeamA() => SpawnWithTeam("TeamA", spawnPointA.position);
    public void OnJoinTeamB() => SpawnWithTeam("TeamB", spawnPointB.position);

    private void SpawnWithTeam(string teamName, Vector3 spawnPos)
    {
        Hashtable hash = new Hashtable();
        hash.Add("Team", teamName);
        hash.Add("IsDead", false);
        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

        teamSelectionPanel.SetActive(false);
        if (sceneCamera != null) sceneCamera.SetActive(false);

        PhotonNetwork.Instantiate(playerPrefab.name, spawnPos, Quaternion.identity);
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (changedProps.ContainsKey("IsDead"))
        {
            CheckWinCondition();
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        CheckWinCondition();
    }

    private void CheckWinCondition()
    {
        int teamA_Alive = 0;
        int teamA_Total = 0;
        int teamB_Alive = 0;
        int teamB_Total = 0;

        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p.CustomProperties.ContainsKey("Team"))
            {
                string team = (string)p.CustomProperties["Team"];
                bool isDead = p.CustomProperties.ContainsKey("IsDead") && (bool)p.CustomProperties["IsDead"];

                if (team == "TeamA")
                {
                    teamA_Total++;
                    if (!isDead) teamA_Alive++;
                }
                else if (team == "TeamB")
                {
                    teamB_Total++;
                    if (!isDead) teamB_Alive++;
                }
            }
        }

        if (teamA_Total > 0 && teamB_Total > 0)
        {
            if (teamA_Alive == 0)
            {
                ShowGameOver("TeamB");
            }
            else if (teamB_Alive == 0)
            {
                ShowGameOver("TeamA");
            }
        }
    }

    private void ShowGameOver(string winningTeam)
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(true);

        string myTeam = "";
        if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Team"))
        {
            myTeam = (string)PhotonNetwork.LocalPlayer.CustomProperties["Team"];
        }
       
        if (sceneCamera != null) sceneCamera.SetActive(true);

        if (myTeam == winningTeam)
        {
            gameOverText.text = "VICTORY!";
            gameOverText.color = Color.green;
        }
        else
        {
            gameOverText.text = "DEFEAT!";
            gameOverText.color = Color.red;
        }
    }
}