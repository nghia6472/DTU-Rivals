using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class GameManager : MonoBehaviourPunCallbacks
{
    [Header("Player Prefab & Spawns")]
    [SerializeField] GameObject playerPrefab;
    [SerializeField] Transform spawnPointA;
    [SerializeField] Transform spawnPointB;
    [SerializeField] GameObject sceneCamera;
    
    [Header("Team & Loading UI")]
    [SerializeField] GameObject teamSelectionPanel;
    [SerializeField] GameObject loadingPanel;
    public float loadingDuration = 2f;

    [Header("Match Settings")]
    public int roundsToWin = 2;
    public float roundDuration = 120f;
    public float delayBetweenRounds = 5f; 
    public float prepDuration = 30f; 

    [Header("Match UI")]
    public TMP_Text timerText;
    public TMP_Text teamAScoreText;
    public TMP_Text teamBScoreText;
    public GameObject prepTextObj;
    private TMP_Text prepTextComponent;

    [Header("Shop Integration")]
    public ShopManager shopManager;

    [Header("Round & Game Over UI")]
    public GameObject roundAnnouncementPanel;
    public TMP_Text roundAnnouncementText;
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;

    [Header("Audio")]
    public AudioSource matchAudioSource;
    public AudioClip tickSound;  
    public AudioClip startSound; 

    private int scoreTeamA = 0;
    private int scoreTeamB = 0;
    private bool isPlaying = false;
    private string myTeam = "";
    private GameObject myPlayerInstance;
    private int lastTickSecond = -1; 
    private int currentRound = 1;

    public static bool isMatchStarted = false; 

    void Start()
    {
        if (loadingPanel != null) loadingPanel.SetActive(true);
        if (teamSelectionPanel != null) teamSelectionPanel.SetActive(false);
        
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (roundAnnouncementPanel != null) roundAnnouncementPanel.SetActive(false);
        if (sceneCamera != null) sceneCamera.SetActive(true);
        if (prepTextObj != null) 
        {
            prepTextObj.SetActive(false);
            prepTextComponent = prepTextObj.GetComponent<TMP_Text>();
        }
        
        isMatchStarted = false;
        
        if (CursorController.Instance != null) 
        {
            CursorController.Instance.SetCursorState(false);
        }

        StartCoroutine(TransitionToTeamSelection());
    }

    private IEnumerator TransitionToTeamSelection()
    {
        yield return new WaitForSeconds(loadingDuration);

        if (loadingPanel != null) loadingPanel.SetActive(false);
        if (teamSelectionPanel != null) teamSelectionPanel.SetActive(true);
    }

    public bool CanOpenShop()
    {
        return !string.IsNullOrEmpty(myTeam) && !isMatchStarted && isPlaying;
    }

    private void Update()
    {
        if (!string.IsNullOrEmpty(myTeam) && !PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey("StartTime"))
        {
            if (prepTextObj != null)
            {
                prepTextObj.SetActive(true);
                if (prepTextComponent != null) prepTextComponent.text = "Waiting for players...";
            }
            if (timerText != null) timerText.text = "--:--";
            return;
        }

        if (isPlaying && PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey("StartTime"))
        {
            double startTime = (double)PhotonNetwork.CurrentRoom.CustomProperties["StartTime"];
            float timer = (float)(PhotonNetwork.Time - startTime);

            if (timer < prepDuration)
            {
                isMatchStarted = false; 
                float prepTimeRemaining = prepDuration - timer;
                
                int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(prepTimeRemaining));
                int currentSecond = totalSeconds;

                if (roundAnnouncementPanel != null) roundAnnouncementPanel.SetActive(false);
                
                if (prepTextObj != null && !prepTextObj.activeSelf) prepTextObj.SetActive(true);
                if (prepTextComponent != null) prepTextComponent.text = "PREP PHASE"; 

                if (timerText != null)
                {
                    int minutes = totalSeconds / 60;
                    int seconds = totalSeconds % 60;
                    timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
                    timerText.color = Color.red; 
                }

                if (matchAudioSource != null && currentSecond <= 5 && currentSecond != lastTickSecond)
                {
                    lastTickSecond = currentSecond; 
                    if (currentSecond > 0 && tickSound != null) matchAudioSource.PlayOneShot(tickSound); 
                }
            }
            else
            {
                if (!isMatchStarted)
                {
                    isMatchStarted = true; 
                    if (prepTextObj != null) prepTextObj.SetActive(false);
                    if (matchAudioSource != null && startSound != null) matchAudioSource.PlayOneShot(startSound); 

                    if (shopManager != null && shopManager.isShopOpen)
                    {
                        shopManager.CloseShop();
                    }
                }

                float timePassedInRound = timer - prepDuration;
                float timeRemaining = roundDuration - timePassedInRound;

                int totalSecs = Mathf.Max(0, Mathf.CeilToInt(timeRemaining));

                if (timerText != null)
                {
                    int minutes = totalSecs / 60;
                    int seconds = totalSecs % 60;
                    timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
                    timerText.color = (totalSecs <= 30) ? Color.red : Color.green;
                }

                if (totalSecs <= 0 && PhotonNetwork.IsMasterClient)
                {
                    isPlaying = false; 
                    photonView.RPC("RPC_EndRound", RpcTarget.All, "TimeOut");
                }
            }
        }
    }

    public void OnJoinTeamA() => JoinTeam("TeamA");
    public void OnJoinTeamB() => JoinTeam("TeamB");

    private void JoinTeam(string teamName)
    {
        myTeam = teamName;
        teamSelectionPanel.SetActive(false);
        SpawnMyPlayer();

        if (CursorController.Instance != null) CursorController.Instance.SetCursorState(true);
    }

    private void SpawnMyPlayer()
    {
        Hashtable hash = new Hashtable();
        hash.Add("Team", myTeam);
        hash.Add("IsDead", false);
        hash.Add("RoundReady", currentRound); 
        
        if (!PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Cash"))
        {
            hash.Add("Cash", 800); 
        }

        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

        if (sceneCamera != null) sceneCamera.SetActive(false);

        if (myPlayerInstance != null) PhotonNetwork.Destroy(myPlayerInstance);

        Vector3 spawnPos = (myTeam == "TeamA") ? spawnPointA.position : spawnPointB.position;
        myPlayerInstance = PhotonNetwork.Instantiate(playerPrefab.name, spawnPos, Quaternion.identity);
    }

    private void CheckAllPlayersReady()
    {
        if (!PhotonNetwork.IsMasterClient || isPlaying) return;

        int readyPlayers = 0;
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p.CustomProperties.ContainsKey("RoundReady") && (int)p.CustomProperties["RoundReady"] == currentRound)
            {
                readyPlayers++;
            }
        }

        if (readyPlayers == PhotonNetwork.CurrentRoom.PlayerCount)
        {
            SetRoundStartTime();
            photonView.RPC("RPC_StartRound", RpcTarget.All);
        }
    }

    private void SetRoundStartTime()
    {
        Hashtable roomProps = new Hashtable();
        roomProps.Add("StartTime", PhotonNetwork.Time);
        PhotonNetwork.CurrentRoom.SetCustomProperties(roomProps);
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (changedProps.ContainsKey("RoundReady"))
        {
            CheckAllPlayersReady();
        }

        if (!isPlaying || !PhotonNetwork.IsMasterClient) return;

        if (changedProps.ContainsKey("IsDead"))
        {
            bool isDead = (bool)changedProps["IsDead"];
            if (isDead == true) CheckRoundWinCondition();
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        CheckAllPlayersReady();

        if (!isPlaying || !PhotonNetwork.IsMasterClient) return;
        CheckRoundWinCondition();
    }

    private void CheckRoundWinCondition()
    {
        int teamA_Alive = 0, teamA_Total = 0;
        int teamB_Alive = 0, teamB_Total = 0;

        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p.CustomProperties.ContainsKey("Team"))
            {
                string team = (string)p.CustomProperties["Team"];
                bool isDead = p.CustomProperties.ContainsKey("IsDead") && (bool)p.CustomProperties["IsDead"];

                if (team == "TeamA") { teamA_Total++; if (!isDead) teamA_Alive++; }
                else if (team == "TeamB") { teamB_Total++; if (!isDead) teamB_Alive++; }
            }
        }

        if (teamA_Total > 0 && teamB_Total > 0)
        {
            if (teamA_Alive == 0) 
            {
                isPlaying = false;
                photonView.RPC("RPC_EndRound", RpcTarget.All, "TeamB");
            }
            else if (teamB_Alive == 0) 
            {
                isPlaying = false;
                photonView.RPC("RPC_EndRound", RpcTarget.All, "TeamA");
            }
        }
    }

    [PunRPC]
    private void RPC_StartRound()
    {
        isPlaying = true;
        if (roundAnnouncementPanel != null) roundAnnouncementPanel.SetActive(false);
    }

    [PunRPC]
    private void RPC_EndRound(string winnerTeam)
    {
        isPlaying = false;
        
        currentRound++; 
        
        if (shopManager != null) shopManager.CloseShop(); 

        if (PhotonNetwork.IsMasterClient)
        {
            Hashtable roomProps = new Hashtable();
            roomProps.Add("StartTime", null);
            PhotonNetwork.CurrentRoom.SetCustomProperties(roomProps);
        }

        if (!string.IsNullOrEmpty(myTeam) && PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Cash"))
        {
            int currentCash = (int)PhotonNetwork.LocalPlayer.CustomProperties["Cash"];
            int bonus = 0;

            if (winnerTeam == "TimeOut") bonus = 1000;
            else if (myTeam == winnerTeam) bonus = 3000;
            else bonus = 1900;

            currentCash += bonus;
            
            if (currentCash > 9000) currentCash = 9000;

            Hashtable hash = new Hashtable();
            hash.Add("Cash", currentCash);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
        }

        if (winnerTeam == "TeamA") scoreTeamA++;
        else if (winnerTeam == "TeamB") scoreTeamB++;

        if (teamAScoreText != null) teamAScoreText.text = scoreTeamA.ToString();
        if (teamBScoreText != null) teamBScoreText.text = scoreTeamB.ToString();

        if (roundAnnouncementPanel != null)
        {
            roundAnnouncementPanel.SetActive(true);
            if (winnerTeam == "TimeOut") roundAnnouncementText.text = "OVER TIME";
            else roundAnnouncementText.text = winnerTeam + " VICTORY";
        }

        if (scoreTeamA >= roundsToWin) ShowGameOver("TeamA");
        else if (scoreTeamB >= roundsToWin) ShowGameOver("TeamB");
        else StartCoroutine(NextRoundRoutine());
    }

    private IEnumerator NextRoundRoutine()
    {
        double waitEndTime = PhotonNetwork.Time + delayBetweenRounds;
        
        while (PhotonNetwork.Time < waitEndTime)
        {
            yield return null; 
        }

        if (!string.IsNullOrEmpty(myTeam)) SpawnMyPlayer(); 
    }

    private void ShowGameOver(string winningTeam)
    {
        if (roundAnnouncementPanel != null) roundAnnouncementPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        if (sceneCamera != null) sceneCamera.SetActive(true);
        if (CursorController.Instance != null) CursorController.Instance.SetCursorState(false);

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

    public void ReturnToInsideRoom()
    {
        if (CursorController.Instance != null) CursorController.Instance.SetCursorState(false);

        ExitGames.Client.Photon.Hashtable hash = new ExitGames.Client.Photon.Hashtable();
        hash.Add("Team", "");
        hash.Add("IsDead", false);
        hash.Add("RoundReady", 0);
        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

        if (PhotonNetwork.IsMasterClient) PhotonNetwork.LoadLevel("MainMenu"); 
        else
        {
            if (gameOverText != null)
            {
                gameOverText.text = "Đang chờ Chủ phòng đưa về sảnh...";
                gameOverText.color = Color.yellow;
            }
        }
    }

    public void LeaveRoomAndQuit()
    {
        if (CursorController.Instance != null) CursorController.Instance.SetCursorState(false);

        ExitGames.Client.Photon.Hashtable hash = new ExitGames.Client.Photon.Hashtable();
        hash.Add("Team", "");
        hash.Add("IsDead", false);
        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

        PhotonNetwork.LeaveRoom();
    }

    public override void OnLeftRoom()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        PlayerPrefs.SetInt("RoomDisbanded", 1);
        PlayerPrefs.Save();

        LeaveRoomAndQuit(); 
    }
}