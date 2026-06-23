using UnityEngine;
using Unity.Cinemachine;

public class ScopeController : MonoBehaviour
{
    [Header("Camera References")]
    [SerializeField] private CinemachineCamera thirdPersonCamera;
    [SerializeField] private CinemachineCamera scopeCamera;
    
    [Header("Player Mesh")]
    [SerializeField] private GameObject playerMesh; 

    private Transform currentScopeTarget; 
    public bool IsAiming { get; private set; }

    private bool isSpectatingMode = false;
    private ThirdPersonShooterController targetToSpectate;

    private void Start()
    {
        if (scopeCamera != null) scopeCamera.gameObject.SetActive(false);
        if (thirdPersonCamera != null) thirdPersonCamera.gameObject.SetActive(true);
        
        IsAiming = false;
    }

    public void UpdateCameraPosition()
    {
        if (!isSpectatingMode && IsAiming && scopeCamera != null && currentScopeTarget != null)
        {
            scopeCamera.transform.position = currentScopeTarget.position;
            scopeCamera.transform.rotation = currentScopeTarget.rotation;
        }
    }

    public void UpdateScopeTarget(Transform target)
    {
        currentScopeTarget = target;
        if (scopeCamera != null && !isSpectatingMode)
        {
            scopeCamera.Follow = null; 
            scopeCamera.LookAt = null; 
        }
    }

    public void ToggleScope(bool aimInput)
    {
        if (aimInput == IsAiming) return;
        IsAiming = aimInput;

        if (scopeCamera != null && thirdPersonCamera != null)
        {
            if (scopeCamera.gameObject.activeSelf != IsAiming) scopeCamera.gameObject.SetActive(IsAiming);
            if (thirdPersonCamera.gameObject.activeSelf == IsAiming) thirdPersonCamera.gameObject.SetActive(!IsAiming);

            if (!isSpectatingMode && IsAiming && currentScopeTarget != null)
            {
                scopeCamera.transform.position = currentScopeTarget.position;
                scopeCamera.transform.rotation = currentScopeTarget.rotation;
            }
        }

        if (playerMesh != null)
        {
            playerMesh.SetActive(isSpectatingMode ? false : !IsAiming);
        }
    }
    
    public Transform GetScopeTarget()
    {
        return currentScopeTarget;
    }

    public void SetSpectateTarget(ThirdPersonShooterController target)
    {
        targetToSpectate = target;
        isSpectatingMode = (target != null);

        if (isSpectatingMode)
        {
            if (thirdPersonCamera != null)
            {
                Transform root = target.transform.Find("PlayerCameraRoot");
                if (root == null) root = target.SpineBone;
                if (root == null) root = target.transform;

                thirdPersonCamera.Follow = root;
                thirdPersonCamera.LookAt = root;
            }
            
            if (playerMesh != null) playerMesh.SetActive(false);
        }
        else 
        {
            if (thirdPersonCamera != null)
            {
                thirdPersonCamera.Follow = null;
                thirdPersonCamera.LookAt = null;
            }
        }
    }

    private void LateUpdate()
    {
        if (isSpectatingMode && targetToSpectate != null)
        {
            bool isTargetAiming = targetToSpectate.isAiming_Synced;
            ToggleScope(isTargetAiming);

            if (isTargetAiming && scopeCamera != null)
            {
                WeaponController targetWeapon = targetToSpectate.GetActiveWeapon();
                if (targetWeapon != null && targetWeapon.sightPosition != null)
                {
                    scopeCamera.transform.position = targetWeapon.sightPosition.position;
                    scopeCamera.transform.rotation = targetWeapon.sightPosition.rotation;
                }
                else
                {
                    Transform fallbackRoot = targetToSpectate.SpineBone != null ? targetToSpectate.SpineBone : targetToSpectate.transform;
                    scopeCamera.transform.position = fallbackRoot.position + Vector3.up * 0.2f;
                    scopeCamera.transform.rotation = fallbackRoot.rotation;
                }
            }
        }
    }

    public void DisableAllCameras()
    {
    }
}