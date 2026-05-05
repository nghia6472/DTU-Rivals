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

    private void Start()
    {
        if (scopeCamera != null) scopeCamera.gameObject.SetActive(false);
        if (thirdPersonCamera != null) thirdPersonCamera.gameObject.SetActive(true);
        
        IsAiming = false;
    }

    public void UpdateCameraPosition()
    {
        if (IsAiming && scopeCamera != null && currentScopeTarget != null)
        {
            scopeCamera.transform.position = currentScopeTarget.position;
            scopeCamera.transform.rotation = currentScopeTarget.rotation;
        }
    }

    public void UpdateScopeTarget(Transform target)
    {
        currentScopeTarget = target;
        if (scopeCamera != null)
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

            if (IsAiming && currentScopeTarget != null)
            {
                scopeCamera.transform.position = currentScopeTarget.position;
                scopeCamera.transform.rotation = currentScopeTarget.rotation;
            }

            if (playerMesh != null)
            {
                playerMesh.SetActive(!IsAiming);
            }
        }
    }
}