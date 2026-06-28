using UnityEngine;
using Unity.Cinemachine;

public class CameraSensitivityController : MonoBehaviour
{
    [Header("Camera References")]
    [Tooltip("Camera TP")]
    [SerializeField] private CinemachineCamera thirdPersonCamera;
    [Tooltip("Camera Scope")]
    [SerializeField] private CinemachineCamera scopeCamera;

    [Header("Sensitivity Settings")]
    [Tooltip("Độ nhạy chuột bình thường")]
    [SerializeField] private float normalSensitivity = 1.0f;
    [Tooltip("Độ nhạy chuột khi ngắm (Scope)")]
    [SerializeField] private float aimSensitivity = 0.5f;

    private CinemachineInputAxisController _tpInput;
    private CinemachineInputAxisController _scopeInput;

    private void Start()
    {
        if (thirdPersonCamera != null)
            _tpInput = thirdPersonCamera.GetComponent<CinemachineInputAxisController>();

        if (scopeCamera != null)
            _scopeInput = scopeCamera.GetComponent<CinemachineInputAxisController>();
    }

    public void UpdateSensitivity(bool isAiming)
    {
        float targetSensitivity = isAiming ? aimSensitivity : normalSensitivity;

        if (_tpInput != null)
        {
            foreach (var axis in _tpInput.Controllers)
                axis.Input.Gain = targetSensitivity;
        }

        if (_scopeInput != null)
        {
            foreach (var axis in _scopeInput.Controllers)
                axis.Input.Gain = targetSensitivity;
        }
    }

    public float GetAimSensitivity()
    {
        return aimSensitivity;
    }

    public float GetNormalSensitivity()
    {
        return normalSensitivity;
    }
}