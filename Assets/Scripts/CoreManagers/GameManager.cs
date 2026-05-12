using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using System.Collections;
using System.Collections.Generic;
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

    [Header("Health & Armor UI")]
    public TMP_Text healthText;
    public TMP_Text armorText;

    [Header("Shop Integration")]
    public ShopManager shopManager;

    [Header("Round UI")]
    public GameObject roundAnnouncementPanel;
    public TMP_Text roundAnnouncementText;

    [Header("Team Logos")]
    public Sprite teamALogo;
    public Sprite teamBLogo;

    [Header("Game Over UI - Main")]
    public GameObject gameOverPanel;
    public GameObject victoryPanel;
    public GameObject defeatPanel;

    [Header("Game Over UI - Victory Elements")]
    public TMP_Text victoryMyScoreText;
    public TMP_Text victoryEnemyScoreText;
    public TMP_Text victoryMvpNameText;
    public TMP_Text victoryMvpKdaText;
    public Image victoryMvpAvatar;
    public Image victoryMyTeamIcon;
    public Image victoryEnemyTeamIcon;

    [Header("Game Over UI - Defeat Elements")]
    public TMP_Text defeatMyScoreText;
    public TMP_Text defeatEnemyScoreText;
    public TMP_Text defeatMvpNameText;
    public TMP_Text defeatMvpKdaText;
    public Image defeatMvpAvatar;
    public Image defeatMyTeamIcon;
    public Image defeatEnemyTeamIcon;

    [Header("Avatar Database")]
    public AvatarDatabaseSO avatarDatabase;
    public string avatarPropertyKey = "AvatarID";

    [Header("Debug UI")]
    public GameObject debugPanel;
    public TMP_Text debugText;

    private int scoreTeamA = 0;
    private int scoreTeamB = 0;
    private bool isPlaying = false;
    private string myTeam = "";
    private GameObject myPlayerInstance;
    private int lastTickSecond = -1;
    
    public int currentRound = 1;

    public static bool isMatchStarted = false;
    public int currentLocalArmor = 0; 
    
    public int roundStartArmor = 0; 

    void Start()
    {
        if (loadingPanel != null) loadingPanel.SetActive(true);
        if (teamSelectionPanel != null) teamSelectionPanel.SetActive(false);

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (roundAnnouncementPanel != null) roundAnnouncementPanel.SetActive(false);
        if (sceneCamera != null) sceneCamera.SetActive(true);
        if (debugPanel != null) debugPanel.SetActive(false);

        if (prepTextObj != null)
        {
            prepTextObj.SetActive(false);
            prepTextComponent = prepTextObj.GetComponent<TMP_Text>();
        }

        UpdateHealthUI(100);
        UpdateArmorUI(0);

        isMatchStarted = false;

        if (CursorController.Instance != null)
        {
            CursorController.Instance.SetCursorState(false);
        }

        StartCoroutine(TransitionToTeamSelection());
    }

    public void ShowDebugMessage(string message)
    {
        if (debugPanel != null)
        {
            debugPanel.SetActive(true);
            debugPanel.transform.SetAsLastSibling();
            if (debugText != null) debugText.text = message;
        }
    }

    public void UpdateHealthUI(int currentHealth)
    {
        if (healthText != null)
        {
            healthText.text = currentHealth.ToString();
        }
    }

    public void UpdateArmorUI(int currentArmor)
    {
        currentLocalArmor = currentArmor;

        if (armorText != null)
        {
            armorText.text = currentArmor.ToString();
            if (armorText.transform.parent != null)
            {
                armorText.transform.parent.gameObject.SetActive(currentArmor > 0);
            }
        }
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

                if (currentSecond <= 5 && currentSecond != lastTickSecond)
                {
                    lastTickSecond = currentSecond;
                    if (currentSecond > 0 && MatchAudioManager.Instance != null)
                    {
                        MatchAudioManager.Instance.PlayTickSound();
                    }
                }
            }
            else
            {
                if (!isMatchStarted)
                {
                    isMatchStarted = true;
                    if (prepTextObj != null) prepTextObj.SetActive(false);
                    
                    if (MatchAudioManager.Instance != null)
                    {
                        MatchAudioManager.Instance.PlayStartSound();
                    }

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
        
        currentLocalArmor = 0;
        Hashtable hash = new Hashtable();
        hash.Add("SavedArmor", 0);
        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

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

        Transform spawnTransform = (myTeam == "TeamA") ? spawnPointA : spawnPointB;

        float spacing = 2f;
        
        List<Player> teamMembers = new List<Player>();
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p.CustomProperties.ContainsKey("Team") && (string)p.CustomProperties["Team"] == myTeam)
            {
                teamMembers.Add(p);
            }
        }
        
        if (!teamMembers.Contains(PhotonNetwork.LocalPlayer))
        {
            teamMembers.Add(PhotonNetwork.LocalPlayer);
        }

        teamMembers.Sort((a, b) => a.ActorNumber.CompareTo(b.ActorNumber));
        
        int myIndex = teamMembers.IndexOf(PhotonNetwork.LocalPlayer);
        if (myIndex < 0) myIndex = 0;

        int step = (myIndex + 1) / 2;
        float sign = (myIndex % 2 == 0) ? -1f : 1f;
        if (myIndex == 0) sign = 0f; 

        Vector3 offset = spawnTransform.right * (sign * step * spacing);
        Vector3 spawnPos = spawnTransform.position + offset;

        myPlayerInstance = PhotonNetwork.Instantiate(playerPrefab.name, spawnPos, spawnTransform.rotation);
        
        roundStartArmor = 0;
        if (currentRound > 1 && PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("SavedArmor"))
        {
            roundStartArmor = (int)PhotonNetwork.LocalPlayer.CustomProperties["SavedArmor"];
        }

        UpdateHealthUI(100);
        UpdateArmorUI(roundStartArmor); 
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

        if (PhotonNetwork.CurrentRoom.PlayerCount < 2)
        {
            StartCoroutine(NotEnoughPlayersRoutine());
            return;
        }

        CheckRoundWinCondition();
    }

    private IEnumerator NotEnoughPlayersRoutine()
    {
        isPlaying = false;
        
        ShowDebugMessage("Không đủ người chơi!");
        
        yield return new WaitForSecondsRealtime(2.5f);
        
        ReturnToInsideRoom();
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

            bool isDead = false;
            if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("IsDead"))
            {
                isDead = (bool)PhotonNetwork.LocalPlayer.CustomProperties["IsDead"];
            }

            if (isDead) 
            {
                currentLocalArmor = 0; 
            }

            Hashtable hash = new Hashtable();
            hash.Add("Cash", currentCash);
            hash.Add("SavedArmor", currentLocalArmor); 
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

    private Player GetMVPPlayer()
    {
        Player mvp = null;
        float maxDamage = -1f;

        foreach (Player p in PhotonNetwork.PlayerList)
        {
            float damage = 0f;
            if (p.CustomProperties.ContainsKey("Damage"))
            {
                try { damage = System.Convert.ToSingle(p.CustomProperties["Damage"]); } catch { }
            }

            if (damage > maxDamage)
            {
                maxDamage = damage;
                mvp = p;
            }
        }
        return mvp;
    }

    private void ShowGameOver(string winningTeam)
    {
        if (roundAnnouncementPanel != null) roundAnnouncementPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        if (sceneCamera != null) sceneCamera.SetActive(true);
        if (CursorController.Instance != null) CursorController.Instance.SetCursorState(false);

        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);

        bool isVictory = (myTeam == winningTeam);

        int myScore = (myTeam == "TeamA") ? scoreTeamA : scoreTeamB;
        int enemyScore = (myTeam == "TeamA") ? scoreTeamB : scoreTeamA;

        Sprite myTeamSprite = (myTeam == "TeamA") ? teamALogo : teamBLogo;
        Sprite enemyTeamSprite = (myTeam == "TeamA") ? teamBLogo : teamALogo;

        Player mvpPlayer = GetMVPPlayer();
        string mvpName = mvpPlayer != null ? mvpPlayer.NickName : "Unknown";

        int kills = mvpPlayer != null && mvpPlayer.CustomProperties.ContainsKey("Kills") ? (int)mvpPlayer.CustomProperties["Kills"] : 0;
        int deaths = mvpPlayer != null && mvpPlayer.CustomProperties.ContainsKey("Deaths") ? (int)mvpPlayer.CustomProperties["Deaths"] : 0;
        int assists = mvpPlayer != null && mvpPlayer.CustomProperties.ContainsKey("Assists") ? (int)mvpPlayer.CustomProperties["Assists"] : 0;
        string kdaString = $"{kills}/{deaths}/{assists}";

        Sprite mvpSprite = null;
        if (mvpPlayer != null && mvpPlayer.CustomProperties.ContainsKey(avatarPropertyKey))
        {
            int avatarIndex = (int)mvpPlayer.CustomProperties[avatarPropertyKey];

            if (avatarDatabase != null)
            {
                mvpSprite = avatarDatabase.GetAvatar(avatarIndex);
            }
        }

        if (isVictory)
        {
            if (victoryPanel != null) victoryPanel.SetActive(true);
            if (victoryMyScoreText != null) victoryMyScoreText.text = myScore.ToString();
            if (victoryEnemyScoreText != null) victoryEnemyScoreText.text = enemyScore.ToString();
            if (victoryMvpNameText != null) victoryMvpNameText.text = mvpName;
            if (victoryMvpKdaText != null) victoryMvpKdaText.text = kdaString;

            if (victoryMvpAvatar != null && mvpSprite != null)
            {
                victoryMvpAvatar.sprite = mvpSprite;
            }

            if (victoryMyTeamIcon != null) 
            {
                victoryMyTeamIcon.sprite = myTeamSprite;
                victoryMyTeamIcon.preserveAspect = true;
            }
            if (victoryEnemyTeamIcon != null) 
            {
                victoryEnemyTeamIcon.sprite = enemyTeamSprite;
                victoryEnemyTeamIcon.preserveAspect = true;
            }
        }
        else
        {
            if (defeatPanel != null) defeatPanel.SetActive(true);
            if (defeatMyScoreText != null) defeatMyScoreText.text = myScore.ToString();
            if (defeatEnemyScoreText != null) defeatEnemyScoreText.text = enemyScore.ToString();
            if (defeatMvpNameText != null) defeatMvpNameText.text = mvpName;
            if (defeatMvpKdaText != null) defeatMvpKdaText.text = kdaString;

            if (defeatMvpAvatar != null && mvpSprite != null)
            {
                defeatMvpAvatar.sprite = mvpSprite;
            }

            if (defeatMyTeamIcon != null) 
            {
                defeatMyTeamIcon.sprite = myTeamSprite;
                defeatMyTeamIcon.preserveAspect = true;
            }
            if (defeatEnemyTeamIcon != null) 
            {
                defeatEnemyTeamIcon.sprite = enemyTeamSprite;
                defeatEnemyTeamIcon.preserveAspect = true;
            }
        }
    }

    public void ReturnToInsideRoom()
    {
        if (CursorController.Instance != null) CursorController.Instance.SetCursorState(false);

        ExitGames.Client.Photon.Hashtable hash = new ExitGames.Client.Photon.Hashtable();
        hash.Add("Team", "");
        hash.Add("IsDead", false);
        hash.Add("RoundReady", 0);
        hash.Add("Kills", 0);
        hash.Add("Deaths", 0);
        hash.Add("Assists", 0);
        hash.Add("Damage", 0f);
        hash.Add("SavedArmor", 0);
        hash.Add("Cash", 800);

        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

        if (PhotonNetwork.IsMasterClient) PhotonNetwork.LoadLevel("MainMenu");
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