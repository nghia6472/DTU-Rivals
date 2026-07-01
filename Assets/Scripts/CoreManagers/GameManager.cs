using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using JUTPS.WeaponSystem;
using JUTPS.FX;

public class GameManager : MonoBehaviourPunCallbacks
{
    public static GameManager Instance;

    [Header("Player Prefab & Spawns")]
    [SerializeField] GameObject playerPrefab;
    [SerializeField] Transform[] teamASpawnPoints; 
    [SerializeField] Transform[] teamBSpawnPoints; 

    [Header("Match Settings")]
    public int roundsToWin = 2;
    public float roundDuration = 120f;
    public float delayBetweenRounds = 5f;
    public float prepDuration = 30f;

    [Header("C4 Bomb Settings")]
    public float bombExplodeTime = 45f;
    private bool isBombPlanted = false;
    private double bombPlantTime = 0;
    private bool isBombDefused = false;
    private float frozenBombTime = 0f;

    [Header("Shop Integration")]
    public ShopManager shopManager;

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

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        isMatchStarted = false;

        if (CursorController.Instance != null)
        {
            CursorController.Instance.SetCursorState(false);
        }

        if (MatchUIManager.Instance != null)
        {
            MatchUIManager.Instance.StartLoadingTransition();
        }
    }

    public void UpdateArmorUI(int currentArmor)
    {
        currentLocalArmor = currentArmor;
    }

    public bool CanOpenShop()
    {
        return !string.IsNullOrEmpty(myTeam) && !isMatchStarted && isPlaying;
    }

    public void Local_BombPlanted()
    {
        isBombPlanted = true;
        bombPlantTime = PhotonNetwork.Time;
        MatchUIManager.Instance?.ShowRoundAnnouncement("BOMB PLANTED");
        
        StartCoroutine(HideBombPlantedText());
    }

    private IEnumerator HideBombPlantedText()
    {
        yield return new WaitForSeconds(2.5f);

        if (isPlaying && !isBombDefused) 
        {
            MatchUIManager.Instance?.HideRoundAnnouncement();
        }
    }

    public void Local_BombDefused()
    {
        if (isBombDefused) return; 

        isBombDefused = true;
        frozenBombTime = Mathf.Max(0f, bombExplodeTime - (float)(PhotonNetwork.Time - bombPlantTime));
        
        MatchUIManager.Instance?.ShowRoundAnnouncement("BOMB DEFUSED");

        StartCoroutine(DelayRoundEndAfterDefuse());
    }

    private IEnumerator DelayRoundEndAfterDefuse()
    {
        yield return new WaitForSeconds(2.0f);
        
        if (PhotonNetwork.IsMasterClient && isPlaying)
        {
            photonView.RPC("RPC_EndRound", RpcTarget.All, "TeamB");
        }
    }

    private void Update()
    {
        if (!string.IsNullOrEmpty(myTeam) && !PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey("StartTime"))
        {
            MatchUIManager.Instance?.ShowPrepPhaseText("Waiting for players...");
            MatchUIManager.Instance?.UpdateTimer("--:--", Color.white);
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

                MatchUIManager.Instance?.HideRoundAnnouncement();
                MatchUIManager.Instance?.ShowPrepPhaseText("PREP PHASE");

                int minutes = totalSeconds / 60;
                int seconds = totalSeconds % 60;
                MatchUIManager.Instance?.UpdateTimer(string.Format("{0:00}:{1:00}", minutes, seconds), Color.red);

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
                    MatchUIManager.Instance?.HidePrepPhaseText();
                    
                    if (MatchAudioManager.Instance != null) MatchAudioManager.Instance.PlayStartSound();
                    if (shopManager != null && shopManager.isShopOpen) shopManager.CloseShop();
                }

                if (isBombPlanted)
                {
                    if (isBombDefused)
                    {
                        int seconds = Mathf.FloorToInt(frozenBombTime);
                        int ms = Mathf.FloorToInt((frozenBombTime - seconds) * 100f);
                        MatchUIManager.Instance?.UpdateTimer(string.Format("{0:00}.{1:00}", seconds, ms), Color.cyan);
                    }
                    else
                    {
                        float timePassed = (float)(PhotonNetwork.Time - bombPlantTime);
                        float timeLeft = Mathf.Max(0f, bombExplodeTime - timePassed);
                        
                        int seconds = Mathf.FloorToInt(timeLeft);
                        int ms = Mathf.FloorToInt((timeLeft - seconds) * 100f);
                        MatchUIManager.Instance?.UpdateTimer(string.Format("{0:00}.{1:00}", seconds, ms), Color.red);

                        if (timeLeft <= 0 && PhotonNetwork.IsMasterClient && isPlaying)
                        {
                            photonView.RPC("RPC_EndRound", RpcTarget.All, "TeamA");
                        }
                    }
                }
                else
                {
                    float timePassedInRound = timer - prepDuration;
                    float timeRemaining = roundDuration - timePassedInRound;

                    int totalSecs = Mathf.Max(0, Mathf.CeilToInt(timeRemaining));

                    int minutes = totalSecs / 60;
                    int seconds = totalSecs % 60;
                    Color timerColor = (totalSecs <= 30) ? Color.red : Color.green;
                    MatchUIManager.Instance?.UpdateTimer(string.Format("{0:00}:{1:00}", minutes, seconds), timerColor);

                    if (totalSecs <= 0 && PhotonNetwork.IsMasterClient)
                    {
                        if (isPlaying)
                        {
                            photonView.RPC("RPC_EndRound", RpcTarget.All, "TeamB");
                        }
                    }
                }
            }
        }
    }

    public void OnJoinTeamA()
    {
        if (GetTeamPlayerCount("TeamA") >= 2)
        {
            MatchUIManager.Instance?.ShowSystemMessage("Team Tấn Công đã đầy!");
            return;
        }
        JoinTeam("TeamA");
    }

    public void OnJoinTeamB()
    {
        if (GetTeamPlayerCount("TeamB") >= 2)
        {
            MatchUIManager.Instance?.ShowSystemMessage("Team Phòng Thủ đã đầy!");
            return;
        }
        JoinTeam("TeamB");
    }

    private int GetTeamPlayerCount(string teamName)
    {
        int count = 0;
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p.CustomProperties.ContainsKey("Team") && (string)p.CustomProperties["Team"] == teamName)
            {
                count++;
            }
        }
        return count;
    }

    private void JoinTeam(string teamName)
    {
        myTeam = teamName;
        if (MatchUIManager.Instance != null) MatchUIManager.Instance.ShowLoadingScreen();
        
        currentLocalArmor = 0;
        Hashtable hash = new Hashtable();
        hash.Add("SavedArmor", 0);
        hash.Add("SavedPrimary", "");
        hash.Add("SavedSecondary", "");
        hash.Add("Team", myTeam);
        hash.Add("IsDead", false);
        hash.Add("RoundReady", currentRound);

        if (!PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Cash")) hash.Add("Cash", 800);

        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
        if (CursorController.Instance != null) CursorController.Instance.SetCursorState(true);

        StartCoroutine(SpawnMyPlayerDelayed(0.5f));
    }

    private IEnumerator SpawnMyPlayerDelayed(float delayTime)
    {
        yield return new WaitForSeconds(delayTime); 
        SpawnMyPlayer(); 
        yield return null; 
        if (MatchUIManager.Instance != null) MatchUIManager.Instance.HideLoadingScreen();
    }

    private void SpawnMyPlayer()
    {
        if (myPlayerInstance != null) PhotonNetwork.Destroy(myPlayerInstance);

        List<Player> teamMembers = new List<Player>();
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p.CustomProperties.ContainsKey("Team") && (string)p.CustomProperties["Team"] == myTeam) 
                teamMembers.Add(p);
        }
        
        if (!teamMembers.Contains(PhotonNetwork.LocalPlayer)) 
            teamMembers.Add(PhotonNetwork.LocalPlayer);

        teamMembers.Sort((a, b) => a.ActorNumber.CompareTo(b.ActorNumber));
        int myIndex = teamMembers.IndexOf(PhotonNetwork.LocalPlayer);
        if (myIndex < 0) myIndex = 0;

        Transform[] selectedSpawns = (myTeam == "TeamA") ? teamASpawnPoints : teamBSpawnPoints;
        Transform spawnTransform = selectedSpawns[myIndex % selectedSpawns.Length];

        myPlayerInstance = PhotonNetwork.Instantiate(
            playerPrefab.name, 
            spawnTransform.position, 
            spawnTransform.rotation
        );
        
        roundStartArmor = 0;
        string savedPrimary = "";
        string savedSecondary = "";

        if (currentRound > 1)
        {
            if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("SavedArmor"))
                roundStartArmor = (int)PhotonNetwork.LocalPlayer.CustomProperties["SavedArmor"];
                
            if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("SavedPrimary"))
                savedPrimary = (string)PhotonNetwork.LocalPlayer.CustomProperties["SavedPrimary"];
                
            if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("SavedSecondary"))
                savedSecondary = (string)PhotonNetwork.LocalPlayer.CustomProperties["SavedSecondary"];

            if (myPlayerInstance != null)
            {
                Weapon[] allWeapons = myPlayerInstance.GetComponentsInChildren<Weapon>(true);
                
                foreach(Weapon w in allWeapons)
                {
                    string wName = w.gameObject.name.Replace("(Clone)", "").Trim();
                    if (wName != "Hands") w.gameObject.SetActive(false);
                }

                if (!string.IsNullOrEmpty(savedPrimary))
                {
                    foreach (Weapon w in allWeapons)
                    {
                        if (w.gameObject.name.Replace("(Clone)", "").Trim() == savedPrimary) 
                            w.gameObject.SetActive(true);
                    }
                }

                if (!string.IsNullOrEmpty(savedSecondary))
                {
                    foreach (Weapon w in allWeapons)
                    {
                        if (w.gameObject.name.Replace("(Clone)", "").Trim() == savedSecondary) 
                            w.gameObject.SetActive(true);
                    }
                }
            }
        }
        
        UpdateArmorUI(roundStartArmor);
        ActivateHitMarkerEffect();
    }

    private void CheckAllPlayersReady()
    {
        if (!PhotonNetwork.IsMasterClient || isPlaying) return;

        if (PhotonNetwork.CurrentRoom.PlayerCount < 2) return;

        int readyPlayers = 0;
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p.CustomProperties.ContainsKey("RoundReady") && (int)p.CustomProperties["RoundReady"] == currentRound) 
                readyPlayers++;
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
        if (changedProps.ContainsKey("RoundReady")) CheckAllPlayersReady();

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

        if (!PhotonNetwork.IsMasterClient) return;

        if (PhotonNetwork.CurrentRoom.PlayerCount < 2)
        {
            HandleForfeitWin();
            return;
        }

        if (isPlaying)
        {
            CheckRoundWinCondition();
        }
    }

    private void HandleForfeitWin()
    {
        isPlaying = false;
        
        string winnerTeam = myTeam;

        if (winnerTeam == "TeamA") scoreTeamA = roundsToWin;
        else if (winnerTeam == "TeamB") scoreTeamB = roundsToWin;

        MatchUIManager.Instance?.UpdateScores(scoreTeamA, scoreTeamB);
        MatchUIManager.Instance?.ShowRoundAnnouncement("OPPONENT FORFEITED");

        ShowGameOver(winnerTeam);
    }

    private void CheckRoundWinCondition()
    {
        if (!isPlaying) return; 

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
                if (!isBombPlanted)
                {
                    photonView.RPC("RPC_EndRound", RpcTarget.All, "TeamB");
                }
            }
            else if (teamB_Alive == 0)
            {
                photonView.RPC("RPC_EndRound", RpcTarget.All, "TeamA");
            }
        }
    }

    [PunRPC]
    private void RPC_StartRound()
    {
        isPlaying = true;
        MatchUIManager.Instance?.HideRoundAnnouncement();
    }

    [PunRPC]
    private void RPC_EndRound(string winnerTeam)
    {
        if (!isPlaying) return; 
        
        isPlaying = false;
        currentRound++;

        isBombPlanted = false;
        isBombDefused = false;

        if (SpectatorManager.Instance != null) SpectatorManager.Instance.StopSpectating();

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
            int bonus = (myTeam == winnerTeam) ? 3000 : 1900; 

            currentCash += bonus;
            if (currentCash > 9000) currentCash = 9000;

            bool isDead = false;
            if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("IsDead"))
            {
                isDead = (bool)PhotonNetwork.LocalPlayer.CustomProperties["IsDead"];
            }

            string myPrimary = "";
            string mySecondary = "";

            if (!isDead && myPlayerInstance != null)
            {
                Weapon[] activeWeapons = myPlayerInstance.GetComponentsInChildren<Weapon>(false);
                foreach (Weapon w in activeWeapons)
                {
                    string wName = w.gameObject.name.Replace("(Clone)", "").Trim();
                    if (wName == "Hands") continue;
                    if (wName == "Anubis") 
                    {
                        mySecondary = wName;
                    }
                    else 
                    {
                        myPrimary = wName;
                    }
                }
            }
            else 
            {
                currentLocalArmor = 0;
            }

            Hashtable hash = new Hashtable();
            hash.Add("Cash", currentCash);
            hash.Add("SavedArmor", currentLocalArmor); 
            hash.Add("SavedPrimary", myPrimary);
            hash.Add("SavedSecondary", mySecondary);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
        }

        if (winnerTeam == "TeamA") scoreTeamA++;
        else if (winnerTeam == "TeamB") scoreTeamB++;

        MatchUIManager.Instance?.UpdateScores(scoreTeamA, scoreTeamB);
        MatchUIManager.Instance?.ShowRoundAnnouncement(winnerTeam + " VICTORY");

        if (scoreTeamA >= roundsToWin) ShowGameOver("TeamA");
        else if (scoreTeamB >= roundsToWin) ShowGameOver("TeamB");
        else StartCoroutine(NextRoundRoutine());
    }

    private IEnumerator NextRoundRoutine()
    {
        yield return new WaitForSeconds(delayBetweenRounds);

        if (!string.IsNullOrEmpty(myTeam)) 
        {
            Hashtable hash = new Hashtable();
            hash.Add("IsDead", false);
            hash.Add("RoundReady", currentRound);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

            MatchUIManager.Instance?.HideRoundAnnouncement();
            SpawnMyPlayer();
            
            yield return new WaitForEndOfFrame();
            ActivateHitMarkerEffect();
        }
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
        StartCoroutine(GameOverRoutine(winningTeam));
    }

    private IEnumerator GameOverRoutine(string winningTeam)
    {
        yield return new WaitForSeconds(4.0f); 

        if (CursorController.Instance != null) 
            CursorController.Instance.SetCursorState(false);

        Player mvp = GetMVPPlayer();
        MatchUIManager.Instance?.ShowGameOver(myTeam, winningTeam, scoreTeamA, scoreTeamB, mvp);
    }

    public void ReturnToInsideRoom()
    {
        if (CursorController.Instance != null) 
            CursorController.Instance.SetCursorState(false);

        if (SpectatorManager.Instance != null) 
            SpectatorManager.Instance.StopSpectating();

        HitMarkerEffect hitEffect = FindObjectOfType<HitMarkerEffect>();
        if (hitEffect != null) 
        {
            hitEffect.enabled = false;
            Debug.Log("🔒 HitMarkerEffect đã tắt khi rời trận");
        }

        if (PlayerPrefs.GetInt("RoomDisbanded", 0) == 1)
        {
            LeaveRoomAndQuit();
            return;
        }

        ExitGames.Client.Photon.Hashtable hash = new ExitGames.Client.Photon.Hashtable();
        hash.Add("Team", "");
        hash.Add("IsDead", false);
        hash.Add("RoundReady", 0);
        hash.Add("Kills", 0);
        hash.Add("Deaths", 0);
        hash.Add("Assists", 0);
        hash.Add("Damage", 0f);
        hash.Add("SavedArmor", 0);
        hash.Add("SavedPrimary", "");
        hash.Add("SavedSecondary", "");
        hash.Add("Cash", 800);

        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

        if (PhotonNetwork.IsMasterClient) 
            PhotonNetwork.LoadLevel("MainMenu");
    }

    public void LeaveRoomAndQuit()
    {
        if (CursorController.Instance != null) 
            CursorController.Instance.SetCursorState(false);

        if (SpectatorManager.Instance != null) 
            SpectatorManager.Instance.StopSpectating();

        HitMarkerEffect hitEffect = FindObjectOfType<HitMarkerEffect>();
        if (hitEffect != null) 
        {
            hitEffect.enabled = false;
            Debug.Log("🔒 HitMarkerEffect đã tắt khi thoát phòng");
        }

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
    }

    /// <summary>
    /// </summary>
    private void ActivateHitMarkerEffect()
    {
        StartCoroutine(ActivateHitMarkerEffectCoroutine());
    }

    /// <summary>
    /// </summary>
    private IEnumerator ActivateHitMarkerEffectCoroutine()
    {
        yield return null;
        
        HitMarkerEffect hitEffect = FindObjectOfType<HitMarkerEffect>();
        
        if (hitEffect != null)
        {
            if (!hitEffect.enabled)
            {
                hitEffect.enabled = true;
                Debug.Log("GameManager: HitMarkerEffect đã được kích hoạt!");
            }
        }
        else
        {
            Debug.LogWarning("GameManager: Đang retry tìm HitMarkerEffect...");
            yield return new WaitForSeconds(0.5f);
            
            hitEffect = FindObjectOfType<HitMarkerEffect>();
            if (hitEffect != null && !hitEffect.enabled)
            {
                hitEffect.enabled = true;
                Debug.Log("GameManager: HitMarkerEffect đã được kích hoạt (retry)!");
            }
            else if (hitEffect == null)
            {
                Debug.LogError("GameManager: KHÔNG tìm thấy HitMarkerEffect sau 2 lần thử!");
            }
        }
    }
}