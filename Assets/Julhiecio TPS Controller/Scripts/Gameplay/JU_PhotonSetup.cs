using UnityEngine;
using Photon.Pun;
using JUTPS;
using JUTPS.CameraSystems;

[RequireComponent(typeof(PhotonView))]
public class JU_PhotonSetup : MonoBehaviourPun
{
    private JUCharacterController juController;

    void Start()
    {
        juController = GetComponent<JUCharacterController>();

        if (!photonView.IsMine)
        {
            if (juController != null) juController.enabled = false;
            
            var footPlacement = GetComponent<JUTPS.JUFootPlacement>();
            if (footPlacement != null) footPlacement.enabled = false;

            var ragdoll = GetComponent<JUTPS.PhysicsScripts.AdvancedRagdollController>();
            if (ragdoll != null) ragdoll.enabled = false;

            var thirdPersonCamera = GetComponentInChildren<JUCameraController>(true);
            if (thirdPersonCamera != null)
            {
                thirdPersonCamera.gameObject.SetActive(false);
            }

            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true; 
        }
    }

    void Update()
    {
        if (!photonView.IsMine || juController == null) return;

        if (GameManager.Instance != null && !GameManager.isMatchStarted)
        {
            juController.UseDefaultControllerInput = false;
        }
        else
        {
            juController.UseDefaultControllerInput = true;
        }
    }

    [PunRPC]
    public void RPC_PerformShot(Vector3 camPos, Vector3 shootDir)
    {
        if (juController != null && juController.WeaponInUseRightHand != null)
        {
            juController.WeaponInUseRightHand.CameraPosition = camPos;
            juController.WeaponInUseRightHand.ShootDirection = shootDir;
            juController.WeaponInUseRightHand.ExecuteShot();
        }
    }

    [PunRPC]
    public void RPC_Reload()
    {
        if (juController != null && juController.WeaponInUseRightHand != null)
        {
            juController.WeaponInUseRightHand.ExecuteReload();
        }
    }

    [PunRPC]
    public void RPC_EmitBulletShell_Global(int dummyParameter)
    {
        if (juController != null && juController.WeaponInUseRightHand != null)
        {
            juController.WeaponInUseRightHand.EmitBulletShell();
        }
    }

    [PunRPC]
    public void RPC_TakeDamage(float damage)
    {
        var health = GetComponent<JUHealth>();
        if (health != null) health.DoDamage(damage);
        
        if (juController != null) juController.TakeDamage(damage);
    }
}