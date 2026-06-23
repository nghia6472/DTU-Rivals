using UnityEngine;
using Photon.Pun;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class SpectatorManager : MonoBehaviour
{
    public static SpectatorManager Instance;

    private List<ThirdPersonShooterController> alivePlayers = new List<ThirdPersonShooterController>();
    private int currentIndex = 0;
    private bool isSpectating = false;

    private ThirdPersonShooterController currentSpectatedPlayer;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void StartSpectating()
    {
        isSpectating = true;
        RefreshAlivePlayers();

        if (alivePlayers.Count == 0) return; 

        SwitchTarget(0);
    }

    public void StopSpectating()
    {
        isSpectating = false;
        
        if (currentSpectatedPlayer != null)
        {
            if (PlayerHealth.LocalPlayerInstance != null)
            {
                var myScope = PlayerHealth.LocalPlayerInstance.GetComponent<ScopeController>();
                if (myScope != null) myScope.SetSpectateTarget(null);
            }
            currentSpectatedPlayer = null;
        }
    }

    public ThirdPersonShooterController GetCurrentSpectatedPlayer()
    {
        return currentSpectatedPlayer;
    }

    private void Update()
    {
        if (!isSpectating || alivePlayers.Count == 0) return;

        if (Mouse.current.leftButton.wasPressedThisFrame) SwitchTarget(1);
        else if (Mouse.current.rightButton.wasPressedThisFrame) SwitchTarget(-1);
    }

    private void RefreshAlivePlayers()
    {
        alivePlayers.Clear();
        ThirdPersonShooterController[] players = FindObjectsByType<ThirdPersonShooterController>(FindObjectsSortMode.None);

        string myTeam = "";
        if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Team"))
        {
            myTeam = (string)PhotonNetwork.LocalPlayer.CustomProperties["Team"];
        }

        foreach (var p in players)
        {
            var health = p.GetComponent<PlayerHealth>();
            
            if (health != null && health.currentHealth > 0 && !p.photonView.IsMine)
            {
                string theirTeam = "";
                if (p.photonView.Owner != null && p.photonView.Owner.CustomProperties.ContainsKey("Team"))
                {
                    theirTeam = (string)p.photonView.Owner.CustomProperties["Team"];
                }

                if (string.IsNullOrEmpty(myTeam) || theirTeam == myTeam)
                {
                    alivePlayers.Add(p);
                }
            }
        }
    }

    private void SwitchTarget(int direction)
    {
        RefreshAlivePlayers();

        if (alivePlayers.Count == 0) return;

        currentIndex += direction;
        if (currentIndex >= alivePlayers.Count) currentIndex = 0;
        if (currentIndex < 0) currentIndex = alivePlayers.Count - 1;
    }

    private void LateUpdate()
    {
        if (!isSpectating || alivePlayers.Count == 0) return;

        ThirdPersonShooterController target = alivePlayers[currentIndex];
        var health = target.GetComponent<PlayerHealth>();

        if (target == null || health == null || health.currentHealth <= 0)
        {
            SwitchTarget(1);
            return;
        }

        if (currentSpectatedPlayer != target)
        {
            currentSpectatedPlayer = target;
            if (PlayerHealth.LocalPlayerInstance != null)
            {
                var myScope = PlayerHealth.LocalPlayerInstance.GetComponent<ScopeController>();
                if (myScope != null)
                {
                    myScope.SetSpectateTarget(target);
                }
            }
        }
    }
}