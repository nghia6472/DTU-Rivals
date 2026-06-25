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
            bool shouldEnableScope = IsAiming && !isSpectatingMode;

            if (scopeCamera.gameObject.activeSelf != shouldEnableScope) scopeCamera.gameObject.SetActive(shouldEnableScope);
            if (thirdPersonCamera.gameObject.activeSelf == shouldEnableScope) thirdPersonCamera.gameObject.SetActive(!shouldEnableScope);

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
            
            if (scopeCamera != null) scopeCamera.gameObject.SetActive(false);
            if (thirdPersonCamera != null) thirdPersonCamera.gameObject.SetActive(true);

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

    public void DisableAllCameras()
    {
    }
}