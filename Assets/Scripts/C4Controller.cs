using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using TMPro;
using System.Collections;
using Photon.Realtime;

public class C4Controller : MonoBehaviourPun
{
    public string attackingTeam = "TeamA";
    public string defendingTeam = "TeamB";
    public float activateTime = 4f;
    public float defuseTime = 7f;
    public float explodeTime = 45f;
    public float interactRadius = 3f;

    [Header("Audio Settings")]
    public AudioSource beepSource;
    public float maxHearDistance = 25f;

    private bool isActivated = false;
    private bool isDefused = false;
    private float currentProgress = 0f;
    private float countdownTimer = 0f;
    private GameObject localPlayer;
    private bool wasMatchStarted = false;
    private Coroutine statusAnimationCoroutine;

    public static bool isAnyBombActivated = false;
    private bool isDefuseHalfway = false;
    private int interactingPlayerId = -1;

    private void Start()
    {
        if (beepSource != null)
        {
            beepSource.loop = true;
            beepSource.playOnAwake = false;
            beepSource.spatialBlend = 1f;
            beepSource.rolloffMode = AudioRolloffMode.Linear;
            beepSource.minDistance = 2f;
            beepSource.maxDistance = maxHearDistance;
        }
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

        if (interactingPlayerId != -1)
        {
            Player p = PhotonNetwork.CurrentRoom.GetPlayer(interactingPlayerId);
            if (p == null && PhotonNetwork.IsMasterClient)
            {
                photonView.RPC("RPC_SetInteractingPlayer", RpcTarget.All, -1);
            }
        }

        if (isActivated && !isDefused)
        {
            countdownTimer -= Time.deltaTime;
            
            if (countdownTimer <= 0f && PhotonNetwork.IsMasterClient)
            {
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

        bool isDead = false;
        if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("IsDead"))
        {
            isDead = (bool)PhotonNetwork.LocalPlayer.CustomProperties["IsDead"];
        }

        if (!PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Team") || isDead)
        {
            CancelInteraction();
            return;
        }

        float distance = Vector3.Distance(transform.position, localPlayer.transform.position);
        string myTeam = PhotonNetwork.LocalPlayer.CustomProperties["Team"] as string;

        bool isTryingToInteract = false;

        if (distance <= interactRadius)
        {
            bool canActivate = !isActivated && myTeam == attackingTeam && !isAnyBombActivated;
            bool canDefuse = isActivated && !isDefused && myTeam == defendingTeam;

            if (canActivate || canDefuse)
            {
                if (Input.GetKey(KeyCode.F))
                {
                    isTryingToInteract = true;

                    if (interactingPlayerId != -1 && interactingPlayerId != PhotonNetwork.LocalPlayer.ActorNumber)
                    {
                        isTryingToInteract = false;
                    }
                    else
                    {
                        if (interactingPlayerId == -1)
                        {
                            photonView.RPC("RPC_SetInteractingPlayer", RpcTarget.All, PhotonNetwork.LocalPlayer.ActorNumber);
                            currentProgress = (canDefuse && isDefuseHalfway) ? (defuseTime / 2f) : 0f;
                        }

                        MatchUIManager.Instance?.ShowBombProgress();
                        MatchUIManager.Instance?.SetCheckpointMarker(canDefuse, isDefuseHalfway);

                        string baseText = canActivate ? "PLANTING" : "DEFUSING";
                        if (statusAnimationCoroutine == null) 
                        {
                            StartStatusAnimation(baseText);
                        }

                        float requiredTime = canActivate ? activateTime : defuseTime;
                        currentProgress += Time.deltaTime;
                        MatchUIManager.Instance?.UpdateBombProgress(currentProgress / requiredTime);

                        if (canDefuse && !isDefuseHalfway && currentProgress >= (defuseTime / 2f))
                        {
                            MatchUIManager.Instance?.SetCheckpointMarker(true, true);
                            photonView.RPC("RPC_SetDefuseHalfway", RpcTarget.All, true);
                        }

                        if (currentProgress >= requiredTime)
                        {
                            isTryingToInteract = false;
                            CancelInteraction();
                            
                            if (canActivate) photonView.RPC("RPC_SetBombState", RpcTarget.All, true, false);
                            else if (canDefuse) photonView.RPC("RPC_SetBombState", RpcTarget.All, true, true);
                        }
                    }
                }
            }
        }

        if (!isTryingToInteract)
        {
            CancelInteraction();
        }
    }

    private void CancelInteraction()
    {
        if (interactingPlayerId == PhotonNetwork.LocalPlayer.ActorNumber)
        {
            photonView.RPC("RPC_SetInteractingPlayer", RpcTarget.All, -1);
        }
        ResetProgress();
    }

    private void ResetProgress()
    {
        if (currentProgress > 0f || statusAnimationCoroutine != null)
        {
            currentProgress = 0f;
            MatchUIManager.Instance?.HideBombProgress();
            MatchUIManager.Instance?.UpdateBombStatus("");
            
            if (statusAnimationCoroutine != null)
            {
                StopCoroutine(statusAnimationCoroutine);
                statusAnimationCoroutine = null;
            }
        }
    }

    #region Status Text Anim
    private void StartStatusAnimation(string baseText)
    {
        if (statusAnimationCoroutine != null) StopCoroutine(statusAnimationCoroutine);
        statusAnimationCoroutine = StartCoroutine(AnimateStatusText(baseText));
    }

    private IEnumerator AnimateStatusText(string baseText)
    {
        int dots = 0;
        while (true)
        {
            string dotString = new string('.', dots);
            MatchUIManager.Instance?.UpdateBombStatus(baseText + dotString);
            dots = (dots + 1) % 4;
            yield return new WaitForSeconds(0.5f);
        }
    }
    #endregion

    private void ResetBomb()
    {
        isActivated = false;
        isDefused = false;
        isAnyBombActivated = false;
        
        isDefuseHalfway = false;
        interactingPlayerId = -1;

        countdownTimer = explodeTime;
        currentProgress = 0f;

        MatchUIManager.Instance?.HideBombProgress();
        if (beepSource != null) beepSource.Stop();
        
        gameObject.SetActive(true);
    }

    [PunRPC]
    private void RPC_SetInteractingPlayer(int actorNumber)
    {
        interactingPlayerId = actorNumber;
    }

    [PunRPC]
    private void RPC_SetDefuseHalfway(bool state)
    {
        isDefuseHalfway = state;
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