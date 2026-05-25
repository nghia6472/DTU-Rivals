using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

public class C4Controller : MonoBehaviourPun
{
    public string attackingTeam = "TeamA";
    public string defendingTeam = "TeamB";
    public float activateTime = 4f;
    public float defuseTime = 7f;
    public float explodeTime = 45f;
    public float interactRadius = 3f;

    public Image progressBarFill;
    public GameObject progressCanvas;
    public AudioSource beepSource;

    private bool isActivated = false;
    private bool isDefused = false;
    private float currentProgress = 0f;
    private float countdownTimer = 0f;
    private GameObject localPlayer;
    private bool wasMatchStarted = false;

    public static bool isAnyBombActivated = false;

    private void Start()
    {
        ResetBomb();
    }

    private void Update()
    {
        if (GameManager.isMatchStarted && !wasMatchStarted)
        {
            ResetBomb();
            wasMatchStarted = true;
        }
        else if (!GameManager.isMatchStarted && wasMatchStarted)
        {
            wasMatchStarted = false;
        }

        if (!GameManager.isMatchStarted) return;

        if (isActivated && !isDefused)
        {
            countdownTimer -= Time.deltaTime;
            
            if (countdownTimer <= 0f && PhotonNetwork.IsMasterClient)
            {
                FindObjectOfType<GameManager>().photonView.RPC("RPC_EndRound", RpcTarget.All, attackingTeam);
                photonView.RPC("RPC_Explode", RpcTarget.All);
            }
        }

        CheckLocalInteraction();
    }

    private void CheckLocalInteraction()
    {
        if (localPlayer == null)
        {
            GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
            foreach (GameObject p in players)
            {
                if (p.GetComponent<PhotonView>().IsMine)
                {
                    localPlayer = p;
                    break;
                }
            }
            if (localPlayer == null) return;
        }

        if (!PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Team") || 
            (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("IsDead") && 
            (bool)PhotonNetwork.LocalPlayer.CustomProperties["IsDead"]))
        {
            ResetProgress();
            return;
        }

        float distance = Vector3.Distance(transform.position, localPlayer.transform.position);
        string myTeam = PhotonNetwork.LocalPlayer.CustomProperties["Team"] as string;

        if (distance <= interactRadius)
        {
            bool canActivate = !isActivated && myTeam == attackingTeam && !isAnyBombActivated;
            bool canDefuse = isActivated && !isDefused && myTeam == defendingTeam;

            if (canActivate || canDefuse)
            {
                if (Input.GetKey(KeyCode.F))
                {
                    if (progressCanvas != null && !progressCanvas.activeSelf) progressCanvas.SetActive(true);

                    float requiredTime = canActivate ? activateTime : defuseTime;
                    currentProgress += Time.deltaTime;

                    if (progressBarFill != null)
                    {
                        progressBarFill.fillAmount = currentProgress / requiredTime;
                    }

                    if (currentProgress >= requiredTime)
                    {
                        currentProgress = 0f;
                        if (progressCanvas != null) progressCanvas.SetActive(false);

                        if (canActivate)
                        {
                            photonView.RPC("RPC_SetBombState", RpcTarget.All, true, false);
                        }
                        else if (canDefuse)
                        {
                            photonView.RPC("RPC_SetBombState", RpcTarget.All, true, true);
                            if (PhotonNetwork.IsMasterClient)
                            {
                                FindObjectOfType<GameManager>().photonView.RPC("RPC_EndRound", RpcTarget.All, defendingTeam);
                            }
                        }
                    }
                }
                else
                {
                    ResetProgress();
                }
            }
            else
            {
                ResetProgress();
            }
        }
        else
        {
            ResetProgress();
        }
    }

    private void ResetProgress()
    {
        if (currentProgress > 0f)
        {
            currentProgress = 0f;
            if (progressCanvas != null) progressCanvas.SetActive(false);
            if (progressBarFill != null) progressBarFill.fillAmount = 0f;
        }
    }

    private void ResetBomb()
    {
        isActivated = false;
        isDefused = false;
        isAnyBombActivated = false;
        countdownTimer = explodeTime;
        currentProgress = 0f;

        if (progressCanvas != null) progressCanvas.SetActive(false);
        if (progressBarFill != null) progressBarFill.fillAmount = 0f;
        if (beepSource != null) beepSource.Stop();
        
        gameObject.SetActive(true);
    }

    [PunRPC]
    private void RPC_SetBombState(bool activated, bool defused)
    {
        isActivated = activated;
        isDefused = defused;

        if (activated && !defused)
        {
            isAnyBombActivated = true;
            if (GameManager.Instance != null) GameManager.Instance.Local_BombPlanted();
        }

        if (isActivated && !isDefused)
        {
            if (beepSource != null && !beepSource.isPlaying) beepSource.Play();
        }
        else if (isDefused)
        {
            if (beepSource != null && beepSource.isPlaying) beepSource.Stop();
            if (GameManager.Instance != null) GameManager.Instance.Local_BombDefused();
        }
    }

    [PunRPC]
    private void RPC_Explode()
    {
        if (beepSource != null) beepSource.Stop();
        gameObject.SetActive(false);
    }
}