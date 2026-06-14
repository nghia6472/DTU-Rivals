using UnityEngine;
using Unity.Cinemachine;
using Photon.Pun;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class SpectatorController : MonoBehaviour
{
    public static SpectatorController Instance;
    
    private CinemachineCamera spectatorCamera;
    private List<Transform> alivePlayers = new List<Transform>();
    private int currentSpectatorIndex = 0;
    private bool isSpectating = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Update()
    {
        if (!isSpectating) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            SwitchSpectatorTarget(1);
        }
        else if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            SwitchSpectatorTarget(-1);
        }
    }

    public void StartSpectating(CinemachineCamera cam)
    {
        spectatorCamera = cam;
        isSpectating = true;
        
        if (spectatorCamera != null)
        {
            spectatorCamera.transform.SetParent(null);
        }
        
        RefreshAlivePlayers();
        SwitchSpectatorTarget(0);
    }

    private void RefreshAlivePlayers()
    {
        alivePlayers.Clear();
        ThirdPersonShooterController[] allPlayers = FindObjectsByType<ThirdPersonShooterController>(FindObjectsSortMode.None);
        
        foreach (var player in allPlayers)
        {
            if (!player.photonView.IsMine && player.gameObject.activeInHierarchy)
            {
                alivePlayers.Add(player.transform);
            }
        }
    }

    private void SwitchSpectatorTarget(int direction)
    {
        RefreshAlivePlayers();

        if (alivePlayers.Count == 0) return;

        currentSpectatorIndex += direction;

        if (currentSpectatorIndex >= alivePlayers.Count) currentSpectatorIndex = 0;
        else if (currentSpectatorIndex < 0) currentSpectatorIndex = alivePlayers.Count - 1;

        Transform target = alivePlayers[currentSpectatorIndex];
        
        if (spectatorCamera != null)
        {
            spectatorCamera.Follow = target;
            spectatorCamera.LookAt = target;
        }
    }
    
    public void StopSpectating()
    {
        isSpectating = false;
    }
}