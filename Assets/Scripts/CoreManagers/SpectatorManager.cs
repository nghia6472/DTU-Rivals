using UnityEngine;
using Photon.Pun;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class SpectatorManager : MonoBehaviour
{
    public static SpectatorManager Instance;

    private List<ThirdPersonShooterController> alivePlayers = new List<ThirdPersonShooterController>();
    private int currentIndex = 0;
    private bool isSpectating = false;

    private CinemachineCamera spectatorCam;
    private Transform spectatorTarget;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        spectatorTarget = new GameObject("SpectatorTarget").transform;
        spectatorTarget.SetParent(transform);
    }

    public void StartSpectating(CinemachineCamera cam)
    {
        spectatorCam = cam;
        isSpectating = true;

        if (spectatorCam != null)
        {
            spectatorCam.Follow = spectatorTarget;
            spectatorCam.LookAt = spectatorTarget;
        }

        SwitchTarget(0);
    }

    public void StopSpectating()
    {
        isSpectating = false;
    }

    private void Update()
    {
        if (!isSpectating) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            SwitchTarget(1);
        }
        else if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            SwitchTarget(-1);
        }
    }

    private void SwitchTarget(int direction)
    {
        alivePlayers.Clear();
        ThirdPersonShooterController[] players = FindObjectsByType<ThirdPersonShooterController>(FindObjectsSortMode.None);

        foreach (var p in players)
        {
            var health = p.GetComponent<PlayerHealth>();
            if (health != null && health.currentHealth > 0 && !p.photonView.IsMine)
            {
                alivePlayers.Add(p);
            }
        }

        if (alivePlayers.Count == 0) return;

        currentIndex += direction;
        if (currentIndex >= alivePlayers.Count) currentIndex = 0;
        if (currentIndex < 0) currentIndex = alivePlayers.Count - 1;
    }

    private void LateUpdate()
    {
        if (!isSpectating || alivePlayers.Count == 0 || spectatorCam == null) return;

        ThirdPersonShooterController target = alivePlayers[currentIndex];
        var health = target.GetComponent<PlayerHealth>();

        if (target == null || health == null || health.currentHealth <= 0)
        {
            SwitchTarget(1);
            return;
        }

        Vector3 headPos = target.transform.position + Vector3.up * 1.5f;
        
        float pitch = target.GetSpineRotation();
        Quaternion targetRotation = target.transform.rotation * Quaternion.Euler(pitch, 0, 0);

        if (target.isAiming_Synced)
        {
            spectatorTarget.position = headPos + targetRotation * new Vector3(0, 0, 0.3f);
            spectatorCam.Lens.FieldOfView = 30f;
        }
        else
        {
            spectatorTarget.position = headPos - targetRotation * Vector3.forward * 2.5f + targetRotation * Vector3.right * 0.7f;
            spectatorCam.Lens.FieldOfView = 60f;
        }

        spectatorTarget.rotation = targetRotation;
    }
}