using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;
using Photon.Realtime;

public class MatchUIManager : MonoBehaviour
{
    public static MatchUIManager Instance;

    [Header("Team & Loading UI")]
    [SerializeField] private GameObject teamSelectionPanel;
    [SerializeField] private GameObject loadingPanel;
    public float loadingDuration = 2f;

    [Header("HUD Elements (Ẩn lúc chờ)")]
    [Tooltip("Kéo Crosshair, Hp & Armor Panel, Weapon Info Panel... vào đây để ẩn lúc chọn Team")]
    public GameObject[] hudElementsToHide;

    [Header("Match UI")]
    public TMP_Text timerText;
    public TMP_Text teamAScoreText;
    public TMP_Text teamBScoreText;
    public GameObject prepTextObj;
    private TMP_Text prepTextComponent;

    [Header("Health & Armor UI")]
    public TMP_Text healthText;
    public TMP_Text armorText;

    [Header("Round UI")]
    public GameObject roundAnnouncementPanel;
    public TMP_Text roundAnnouncementText;

    [Header("Bomb Progress UI")]
    public GameObject bombProgressContainer;
    public Image bombProgressBarFill;
    public TMP_Text statusText;

    [Header("Checkpoint UI")]
    public Image checkpointMarkerImage;
    public Color checkpointDefaultColor = Color.white;
    public Color checkpointReachedColor = Color.green;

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

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (roundAnnouncementPanel != null) roundAnnouncementPanel.SetActive(false);
        if (debugPanel != null) debugPanel.SetActive(false);

        if (bombProgressContainer != null) bombProgressContainer.SetActive(false);

        if (prepTextObj != null)
        {
            prepTextObj.SetActive(false);
            prepTextComponent = prepTextObj.GetComponent<TMP_Text>();
        }
    }

    private void ToggleHUDElements(bool state)
    {
        foreach (GameObject element in hudElementsToHide)
        {
            if (element != null) element.SetActive(state);
        }
    }

    #region Bomb Progress
    public void ShowBombProgress()
    {
        if (bombProgressContainer != null) bombProgressContainer.SetActive(true);
    }

    public void HideBombProgress()
    {
        if (bombProgressContainer != null) bombProgressContainer.SetActive(false);
    }

    public void UpdateBombProgress(float fillAmount)
    {
        if (bombProgressBarFill != null) bombProgressBarFill.fillAmount = fillAmount;
    }

    public void UpdateBombStatus(string status)
    {
        if (statusText != null) statusText.text = status;
    }

    public void SetCheckpointMarker(bool show, bool hasReached = false)
    {
        if (checkpointMarkerImage != null)
        {
            checkpointMarkerImage.gameObject.SetActive(show);
            if (show)
            {
                checkpointMarkerImage.color = hasReached ? checkpointReachedColor : checkpointDefaultColor;
            }
        }
    }
    #endregion

    #region Loading & Team Selection
    public void StartLoadingTransition()
    {
        if (loadingPanel != null) loadingPanel.SetActive(true);
        if (teamSelectionPanel != null) teamSelectionPanel.SetActive(false);
        
        ToggleHUDElements(false); 
        
        StartCoroutine(TransitionToTeamSelection());
    }

    private IEnumerator TransitionToTeamSelection()
    {
        yield return new WaitForSeconds(loadingDuration);

        if (loadingPanel != null) loadingPanel.SetActive(false);
        if (teamSelectionPanel != null) teamSelectionPanel.SetActive(true);
    }

    public void ShowLoadingScreen()
    {
        if (teamSelectionPanel != null) teamSelectionPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(true);
        ToggleHUDElements(false);
    }

    public void HideLoadingScreen()
    {
        if (loadingPanel != null) loadingPanel.SetActive(false);
    }

    public void HideTeamSelection()
    {
        if (teamSelectionPanel != null) teamSelectionPanel.SetActive(false);
        
        ToggleHUDElements(true); 
    }
    #endregion

    #region Match HUD Updates
    public void UpdateHealth(int currentHealth)
    {
        if (healthText != null) healthText.text = currentHealth.ToString();
    }

    public void UpdateArmor(int currentArmor)
    {
        if (armorText != null)
        {
            armorText.text = currentArmor.ToString();
            if (armorText.transform.parent != null)
            {
                armorText.transform.parent.gameObject.SetActive(currentArmor > 0);
            }
        }
    }

    public void UpdateTimer(string timeString, Color color)
    {
        if (timerText != null)
        {
            timerText.text = timeString;
            timerText.color = color;
        }
    }

    public void UpdateScores(int scoreTeamA, int scoreTeamB)
    {
        if (teamAScoreText != null) teamAScoreText.text = scoreTeamA.ToString();
        if (teamBScoreText != null) teamBScoreText.text = scoreTeamB.ToString();
    }

    public void ShowPrepPhaseText(string text)
    {
        if (prepTextObj != null)
        {
            prepTextObj.SetActive(true);
            if (prepTextComponent != null) prepTextComponent.text = text;
        }
    }

    public void HidePrepPhaseText()
    {
        if (prepTextObj != null) prepTextObj.SetActive(false);
    }

    public void ShowRoundAnnouncement(string text)
    {
        if (roundAnnouncementPanel != null)
        {
            roundAnnouncementPanel.SetActive(true);
            if (roundAnnouncementText != null) roundAnnouncementText.text = text;
        }
    }

    public void HideRoundAnnouncement()
    {
        if (roundAnnouncementPanel != null) roundAnnouncementPanel.SetActive(false);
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
    #endregion

    #region Game Over UI
    public void ShowGameOver(string myTeam, string winningTeam, int scoreTeamA, int scoreTeamB, Player mvpPlayer)
    {
        HideRoundAnnouncement();
        ToggleHUDElements(false);

        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);

        bool isVictory = (myTeam == winningTeam);
        int myScore = (myTeam == "TeamA") ? scoreTeamA : scoreTeamB;
        int enemyScore = (myTeam == "TeamA") ? scoreTeamB : scoreTeamA;

        Sprite myTeamSprite = (myTeam == "TeamA") ? teamALogo : teamBLogo;
        Sprite enemyTeamSprite = (myTeam == "TeamA") ? teamBLogo : teamALogo;

        string mvpName = mvpPlayer != null ? mvpPlayer.NickName : "Unknown";
        int kills = mvpPlayer != null && mvpPlayer.CustomProperties.ContainsKey("Kills") ? (int)mvpPlayer.CustomProperties["Kills"] : 0;
        int deaths = mvpPlayer != null && mvpPlayer.CustomProperties.ContainsKey("Deaths") ? (int)mvpPlayer.CustomProperties["Deaths"] : 0;
        int assists = mvpPlayer != null && mvpPlayer.CustomProperties.ContainsKey("Assists") ? (int)mvpPlayer.CustomProperties["Assists"] : 0;
        string kdaString = $"{kills}/{deaths}/{assists}";

        Sprite mvpSprite = null;
        if (mvpPlayer != null && mvpPlayer.CustomProperties.ContainsKey(avatarPropertyKey))
        {
            int avatarIndex = (int)mvpPlayer.CustomProperties[avatarPropertyKey];
            if (avatarDatabase != null) mvpSprite = avatarDatabase.GetAvatar(avatarIndex);
        }

        if (isVictory)
        {
            if (victoryPanel != null) victoryPanel.SetActive(true);
            if (victoryMyScoreText != null) victoryMyScoreText.text = myScore.ToString();
            if (victoryEnemyScoreText != null) victoryEnemyScoreText.text = enemyScore.ToString();
            if (victoryMvpNameText != null) victoryMvpNameText.text = mvpName;
            if (victoryMvpKdaText != null) victoryMvpKdaText.text = kdaString;

            if (victoryMvpAvatar != null && mvpSprite != null) victoryMvpAvatar.sprite = mvpSprite;
            if (victoryMyTeamIcon != null) { victoryMyTeamIcon.sprite = myTeamSprite; victoryMyTeamIcon.preserveAspect = true; }
            if (victoryEnemyTeamIcon != null) { victoryEnemyTeamIcon.sprite = enemyTeamSprite; victoryEnemyTeamIcon.preserveAspect = true; }
        }
        else
        {
            if (defeatPanel != null) defeatPanel.SetActive(true);
            if (defeatMyScoreText != null) defeatMyScoreText.text = myScore.ToString();
            if (defeatEnemyScoreText != null) defeatEnemyScoreText.text = enemyScore.ToString();
            if (defeatMvpNameText != null) defeatMvpNameText.text = mvpName;
            if (defeatMvpKdaText != null) defeatMvpKdaText.text = kdaString;

            if (defeatMvpAvatar != null && mvpSprite != null) defeatMvpAvatar.sprite = mvpSprite;
            if (defeatMyTeamIcon != null) { defeatMyTeamIcon.sprite = myTeamSprite; defeatMyTeamIcon.preserveAspect = true; }
            if (defeatEnemyTeamIcon != null) { defeatEnemyTeamIcon.sprite = enemyTeamSprite; defeatEnemyTeamIcon.preserveAspect = true; }
        }
    }
    #endregion
}