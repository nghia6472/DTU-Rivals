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

    public CinemachineCamera ThirdPersonCamera => thirdPersonCamera;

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
            scopeCamera.gameObject.SetActive(IsAiming);
            thirdPersonCamera.gameObject.SetActive(!IsAiming);

            if (!isSpectatingMode && IsAiming && currentScopeTarget != null)
            {
                scopeCamera.transform.position = currentScopeTarget.position;
                scopeCamera.transform.rotation = currentScopeTarget.rotation;
            }

            if (playerMesh != null)
            {
                playerMesh.SetActive(isSpectatingMode ? false : !IsAiming);
            }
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
            var targetScope = target.GetComponent<ScopeController>();
            if (targetScope != null && targetScope.ThirdPersonCamera != null)
            {
                if (thirdPersonCamera != null)
                {
                    thirdPersonCamera.Follow = targetScope.ThirdPersonCamera.Follow;
                    thirdPersonCamera.LookAt = targetScope.ThirdPersonCamera.LookAt;
                }
            }
            else
            {
                if (thirdPersonCamera != null)
                {
                    thirdPersonCamera.Follow = target.transform;
                    thirdPersonCamera.LookAt = target.transform;
                }
            }
            
            if (playerMesh != null) playerMesh.SetActive(false);
        }
        else 
        {
            if (scopeCamera != null)
            {
                scopeCamera.Follow = null;
                scopeCamera.LookAt = null;
            }
        }
    }

    private void LateUpdate()
    {
        if (isSpectatingMode && targetToSpectate != null)
        {
            bool isTargetAiming = targetToSpectate.isAiming_Synced;
            ToggleScope(isTargetAiming);

            if (isTargetAiming)
            {
                var targetScope = targetToSpectate.GetComponent<ScopeController>();
                if (targetScope != null)
                {
                    Transform remoteScopeTarget = targetScope.GetScopeTarget();

                    if (remoteScopeTarget != null && scopeCamera != null)
                    {
                        scopeCamera.transform.position = remoteScopeTarget.position;
                        scopeCamera.transform.rotation = remoteScopeTarget.rotation;
                    }
                    else if (scopeCamera != null)
                    {
                        scopeCamera.transform.position = targetToSpectate.transform.position + Vector3.up * 1.6f;
                        scopeCamera.transform.rotation = targetToSpectate.transform.rotation;
                    }
                }
            }
        }
    }

    public void DisableAllCameras()
    {
        if (thirdPersonCamera != null) thirdPersonCamera.Priority = 0;
        if (scopeCamera != null) scopeCamera.Priority = 0;
        
        if (playerMesh != null) playerMesh.SetActive(true);
    }
}