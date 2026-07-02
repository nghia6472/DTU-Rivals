using UnityEngine;
using Photon.Pun;
using JUTPS;
using JUTPS.CameraSystems;
using JUTPS.InventorySystem;
using JUTPS.ItemSystem;

[RequireComponent(typeof(PhotonView))]
public class JU_PhotonSetup : MonoBehaviourPun
{
    private JUCharacterController juController;

    void Awake()
    {
        if (photonView.IsMine)
        {
            var myCam = GetComponentInChildren<TPSCameraController>(true);
            if (myCam != null)
            {
                myCam.TargetToFollow = this.transform;
            }
        }
    }

    void Start()
    {
        juController = GetComponent<JUCharacterController>();

        if (!photonView.IsMine)
        {
            DisableRemotePlayer();
        }
    }

    void Update()
    {
        if (!photonView.IsMine) 
        {
            if (juController != null && juController.enabled)
            {
                juController.UseDefaultControllerInput = false;
                juController.enabled = false;
            }
            return;
        }

        if (juController != null)
        {
            if (GameManager.Instance != null && !GameManager.isMatchStarted)
                juController.UseDefaultControllerInput = false;
            else
                juController.UseDefaultControllerInput = true;
        }
    }

    private void DisableRemotePlayer()
    {
        if (juController != null) 
        {
            juController.UseDefaultControllerInput = false;
            juController.enabled = false; 
        }

        var inventory = GetComponent<JUInventory>();
        if (inventory != null) inventory.enabled = false;

        var itemSwitch = GetComponent<ItemSwitchManager>();
        if (itemSwitch != null) itemSwitch.enabled = false;

        var footPlacement = GetComponent<JUTPS.JUFootPlacement>();
        if (footPlacement != null) footPlacement.enabled = false;

        var footStep = GetComponent<JUTPS.FX.JUFootstep>();
        if (footStep != null) footStep.enabled = false;

        var ragdoll = GetComponent<JUTPS.PhysicsScripts.AdvancedRagdollController>();
        if (ragdoll != null) ragdoll.enabled = false;

        var thirdPersonCamera = GetComponentInChildren<JUCameraController>(true);
        if (thirdPersonCamera != null)
        {
            thirdPersonCamera.gameObject.SetActive(false); 
        }

        var audioListener = GetComponentInChildren<AudioListener>(true);
        if (audioListener != null) audioListener.enabled = false;

        var rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true; 
        
        var prbv = GetComponent<PhotonRigidbodyView>();
        if (prbv != null) prbv.enabled = false;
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
}