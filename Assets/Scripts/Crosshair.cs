using UnityEngine;
using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine; 
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Crosshair : MonoBehaviourPun
{
    #region FIELDS SERIALIZED

    [Header("References")]
    [Tooltip("Kéo object 'Holder' vào đây")]
    [SerializeField] private CanvasGroup linesCanvasGroup;

    [Tooltip("Kéo object 'Crosshair Dot Holder' vào đây")]
    [SerializeField] private CanvasGroup dotCanvasGroup;
    
    [Tooltip("Kéo object 'Holder' vào đây (để giãn nở)")]
    [SerializeField] private RectTransform holderRectTransform;

    [Header("Settings")]
    [SerializeField] private Vector2 minMaxScale = new Vector2(50.0f, 200.0f);
    [SerializeField] private float defaultScale = 50.0f;
    
    [Header("Interpolation")]
    [SerializeField] private float interpolationSpeed = 10.0f;
    [SerializeField] private float interpolationSpeedDot = 15.0f;

    [Header("Scale Additions")]
    [SerializeField] private float jumpingScaleAddition = 50.0f;
    [SerializeField] private float movementScaleAddition = 25.0f;
    [SerializeField] private float runningScaleAddition = 15.0f;

    #endregion

    #region INTERNAL FIELDS
    private PlayerState _playerState;
    private PlayerLocomotionInput _playerInput;
    private CharacterController _characterController;

    private float _currentScale;
    private float _currentLinesAlpha;
    private float _currentDotAlpha;
    #endregion
    
    private void Awake()
    {
        _currentScale = defaultScale;
        _currentLinesAlpha = 1.0f;
    }

    private void Update()
    {
        if (_playerState == null)
        {
            if (linesCanvasGroup != null) linesCanvasGroup.alpha = 0f;
            if (dotCanvasGroup != null) dotCanvasGroup.alpha = 0f;
            
            FindLocalPlayer();
            return;
        }

        if (holderRectTransform == null) return;

        float targetScale = defaultScale;
        float targetLinesAlpha = 1.0f;
        float targetDotAlpha = 1.0f;

        bool isGrounded = _playerState.InGroundedState();
        bool isSprinting = _playerState.CurrentPlayerMovementState == PlayerMovementState.Sprinting;
        bool isJumping = _playerState.CurrentPlayerMovementState == PlayerMovementState.Jumping;
        
        bool isAiming = _playerInput != null && _playerInput.AimPressed; 

        if (isAiming)
        {
            targetScale = defaultScale * 0.5f; 
            targetLinesAlpha = 0.0f; 
            targetDotAlpha = 0.5f;   
        }
        else
        {
            if (_characterController.velocity.sqrMagnitude > 0.1f)
            {
                targetScale += movementScaleAddition;
            }

            if (isSprinting)
            {
                targetScale += runningScaleAddition;
                targetLinesAlpha = 0.6f; 
            }

            if (!isGrounded || isJumping)
            {
                targetScale += jumpingScaleAddition;
                targetDotAlpha = 1.0f;
            }
        }

        targetScale = Mathf.Clamp(targetScale, minMaxScale.x, minMaxScale.y);

        float deltaTime = Time.deltaTime;
        _currentScale = Mathf.Lerp(_currentScale, targetScale, deltaTime * interpolationSpeed);
        _currentLinesAlpha = Mathf.Lerp(_currentLinesAlpha, targetLinesAlpha, deltaTime * interpolationSpeed);
        _currentDotAlpha = Mathf.Lerp(_currentDotAlpha, targetDotAlpha, deltaTime * interpolationSpeedDot);

        holderRectTransform.sizeDelta = new Vector2(_currentScale, _currentScale);
        
        if (linesCanvasGroup != null) linesCanvasGroup.alpha = _currentLinesAlpha;
        if (dotCanvasGroup != null) dotCanvasGroup.alpha = _currentDotAlpha;
    }

    private void FindLocalPlayer()
    {
        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in players)
        {
            if (p.photonView.IsMine)
            {
                _playerState = p.GetComponent<PlayerState>();
                _playerInput = p.GetComponent<PlayerLocomotionInput>();
                _characterController = p.GetComponent<CharacterController>();
            }
        }
    }
}
