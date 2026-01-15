using UnityEngine;
using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine; 
using UnityEngine.InputSystem;

public class ThirdPersonShooterController : MonoBehaviourPunCallbacks
{
    [Header("Camera")]
    [Tooltip("Third Person Aim Camera")]
    [SerializeField] private CinemachineCamera thirdPersonCamera; 

    [Header("Zoom Settings")]
    [SerializeField] private float normalFOV = 60f;
    [SerializeField] private float aimFOV = 30f;
    [SerializeField] private float zoomSpeed = 10f;
    [Header("Input")]
    [SerializeField] private string aimActionName = "Aim";

    private PlayerInput _playerInput;
    private InputAction _aimAction;

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
    }

    private void Start()
    {
        if (!photonView.IsMine)
        {
            if (thirdPersonCamera != null) 
                thirdPersonCamera.gameObject.SetActive(false);
            return;
        }

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        if (_playerInput != null)
        {
            _aimAction = _playerInput.actions[aimActionName];
            if (_aimAction != null && !_aimAction.enabled) 
                _aimAction.Enable();
        }

        if (thirdPersonCamera != null)
        {
            thirdPersonCamera.gameObject.SetActive(true); 
            var priority = thirdPersonCamera.Priority;
            priority.Value = 20;
            thirdPersonCamera.Priority = priority;
        }
    }

    private void Update()
    {
        if (!photonView.IsMine) return;
        
        if (thirdPersonCamera == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        float targetFOV = normalFOV;
        
        if (_aimAction != null && _aimAction.IsPressed())
        {
            targetFOV = aimFOV;
        }

        var lens = thirdPersonCamera.Lens;
        lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFOV, Time.deltaTime * zoomSpeed);
        thirdPersonCamera.Lens = lens;
    }
}