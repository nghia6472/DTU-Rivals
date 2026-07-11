using UnityEngine;
using Photon.Pun;
using JUTPS;
using JUTPS.CameraSystems;
using JUTPS.InventorySystem;
using JUTPS.ItemSystem;
using JUTPS.WeaponSystem;

[RequireComponent(typeof(PhotonView))]
public class JU_PhotonSetup : MonoBehaviourPun, IPunObservable 
{
    private JUCharacterController juController;
    private JUInventory juInventory; 
    private Animator anim;
    private int lastWeaponID = -2; 

    private Vector3 syncedLookAtPosition;
    private bool syncedFiringMode;
    private bool syncedIsAiming;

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
        juInventory = GetComponent<JUInventory>();
        anim = GetComponent<Animator>();

        if (!photonView.IsMine)
        {
            DisableRemotePlayer();
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            Vector3 lookPos = (juController != null) ? juController.GetLookPosition() : Vector3.zero;
            bool isFiring = (juController != null) ? juController.FiringMode : false;
            bool isAiming = (juController != null) ? juController.IsAiming : false;

            stream.SendNext(lookPos);
            stream.SendNext(isFiring);
            stream.SendNext(isAiming);
        }
        else
        {
            syncedLookAtPosition = (Vector3)stream.ReceiveNext();
            syncedFiringMode = (bool)stream.ReceiveNext();
            syncedIsAiming = (bool)stream.ReceiveNext();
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

            if (anim != null && juController != null && !juController.IsDead)
            {
                juController.IsAiming = syncedIsAiming;
                juController.FiringMode = syncedFiringMode;

                if (juController.HoldableItemInUseRightHand is Weapon wR) wR.GenerateProceduralAnimation = false;
                if (juController.HoldableItemInUseLeftHand is Weapon wL) wL.GenerateProceduralAnimation = false;

                if (juController.PivotItemRotation != null && syncedLookAtPosition != Vector3.zero && syncedFiringMode)
                {
                    Vector3 aimDirection = syncedLookAtPosition - juController.PivotItemRotation.transform.position;
                    if (aimDirection.sqrMagnitude > 0.01f)
                    {
                        Quaternion targetRotation = Quaternion.LookRotation(aimDirection);
                        targetRotation = Quaternion.Euler(targetRotation.eulerAngles.x, targetRotation.eulerAngles.y, 0);
                        
                        juController.PivotItemRotation.transform.rotation = Quaternion.Lerp(
                            juController.PivotItemRotation.transform.rotation, 
                            targetRotation, 
                            30f * Time.deltaTime
                        );
                    }
                }

                float targetWeight = syncedFiringMode ? 1f : 0f;
                float blendSpeed = 25f * Time.deltaTime; 

                anim.SetLayerWeight(1, Mathf.MoveTowards(anim.GetLayerWeight(1), targetWeight, blendSpeed));
                anim.SetLayerWeight(2, Mathf.MoveTowards(anim.GetLayerWeight(2), targetWeight, blendSpeed));
                anim.SetLayerWeight(3, Mathf.MoveTowards(anim.GetLayerWeight(3), targetWeight, blendSpeed));
                anim.SetLayerWeight(4, Mathf.MoveTowards(anim.GetLayerWeight(4), targetWeight, blendSpeed));

                if (juController.AnimatorParameters != null)
                {
                    anim.SetBool(juController.AnimatorParameters.FireMode, syncedFiringMode);
                }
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

        if (juInventory != null)
        {
            int currentID = juInventory.CurrentRightHandItemID;
            
            if (currentID != lastWeaponID)
            {
                photonView.RPC(nameof(RPC_SyncWeapon), RpcTarget.OthersBuffered, currentID);
                lastWeaponID = currentID;
            }
        }
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (!photonView.IsMine && anim != null && juController != null && !juController.IsDead)
        {
            if (syncedFiringMode)
            {
                anim.SetLookAtWeight(1f, 0.3f, 0.8f, 1f, 0.5f);
                anim.SetLookAtPosition(syncedLookAtPosition);

                if (juController.HoldableItemInUseRightHand != null && juController.WeaponHoldingPositions != null)
                {
                    int wieldID = juController.HoldableItemInUseRightHand.ItemWieldPositionID;
                    if (wieldID >= 0 && wieldID < juController.WeaponHoldingPositions.WeaponPositionTransform.Count)
                    {
                        Transform rightHandTarget = juController.WeaponHoldingPositions.WeaponPositionTransform[wieldID];
                        
                        anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 1f);
                        anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 1f);
                        anim.SetIKPosition(AvatarIKGoal.RightHand, rightHandTarget.position);
                        anim.SetIKRotation(AvatarIKGoal.RightHand, rightHandTarget.rotation);

                        if (juController.HoldableItemInUseRightHand.OppositeHandPosition != null)
                        {
                            Transform leftHandTarget = juController.HoldableItemInUseRightHand.OppositeHandPosition;
                            anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
                            anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 1f);
                            anim.SetIKPosition(AvatarIKGoal.LeftHand, leftHandTarget.position);
                            anim.SetIKRotation(AvatarIKGoal.LeftHand, leftHandTarget.rotation);
                        }
                        else
                        {
                            anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                            anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
                        }
                    }
                }
            }
            else
            {
                anim.SetLookAtWeight(0f);
                anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
            }
        }
    }

    private void DisableRemotePlayer()
    {
        if (juController != null) 
        {
            juController.UseDefaultControllerInput = false;
            juController.enabled = false; 
        }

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
    public void RPC_SyncWeapon(int weaponID)
    {
        if (juController == null) juController = GetComponent<JUCharacterController>();
        if (juInventory == null) juInventory = GetComponent<JUInventory>();

        if (juController != null && juInventory != null)
        {
            juController.SwitchToItem(weaponID, true);

            if (juController.HoldableItemInUseRightHand != null)
            {
                juController.HoldableItemInUseRightHand.gameObject.SetActive(true);
            }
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
}