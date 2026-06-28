using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun;

public class PlayerAnimation : MonoBehaviourPun 
{
    [SerializeField] private Animator _animator;
    [SerializeField] private float locomotionBlendSpeed = 8f;
    private PlayerLocomotionInput _playerLocomotionInput;
    private PlayerState _playerState;
    private PlayerController _playerController;
    private ThirdPersonShooterController _shooterController;
    private CharacterController _characterController;
    
    private static int inputXHash = Animator.StringToHash("inputX");
    private static int inputYHash = Animator.StringToHash("inputY");
    private static int inputMagnitudeHash = Animator.StringToHash("inputMagnitude");
    private static int isIdlingHash = Animator.StringToHash("isIdling");
    private static int isGroundedHash = Animator.StringToHash("isGrounded");
    private static int isFallingHash = Animator.StringToHash("isFalling");
    private static int isJumpingHash = Animator.StringToHash("isJumping");

    private Vector2 _currentBlendInput = Vector2.zero;

    private void Awake()
    {
        _playerLocomotionInput = GetComponent<PlayerLocomotionInput>();
        _playerState = GetComponent<PlayerState>();
        _playerController = GetComponent<PlayerController>();
        _shooterController = GetComponent<ThirdPersonShooterController>();
        _characterController = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        UpdateAnimationState();
    }

    private void UpdateAnimationState()
    {
        bool isInteracting = _shooterController != null && _shooterController.isInteractingWithBomb;

        bool isIdling = !isInteracting && _playerState.CurrentPlayerMovementState == PlayerMovementState.Idling;
        bool isRunning = !isInteracting && _playerState.CurrentPlayerMovementState == PlayerMovementState.Running;
        bool isSprinting = !isInteracting && _playerState.CurrentPlayerMovementState == PlayerMovementState.Sprinting;
        bool isJumping = !isInteracting && _playerState.CurrentPlayerMovementState == PlayerMovementState.Jumping;
        bool isFalling = !isInteracting && _playerState.CurrentPlayerMovementState == PlayerMovementState.Falling;
        bool isGrounded = _playerState.InGroundedState();

        Vector3 currentVelocity = new Vector3(_characterController.velocity.x, 0f, _characterController.velocity.z);
        Vector2 inputTarget = Vector2.zero;

        if (currentVelocity.magnitude > 0.1f && !isIdling && !isInteracting)
        {
            Vector3 localVelocity = transform.InverseTransformDirection(currentVelocity).normalized;

            float speedMultiplier = isSprinting ? 1.5f : (isRunning ? 1f : 0.5f);
            
            inputTarget = new Vector2(localVelocity.x, localVelocity.z) * speedMultiplier;
        }

        _currentBlendInput = Vector2.Lerp(_currentBlendInput, inputTarget, locomotionBlendSpeed * Time.deltaTime);
        
        _animator.SetBool(isGroundedHash, isGrounded);
        _animator.SetBool(isIdlingHash, isIdling);
        _animator.SetBool(isFallingHash, isFalling);
        _animator.SetBool(isJumpingHash, isJumping);

        _animator.SetFloat(inputXHash, _currentBlendInput.x);
        _animator.SetFloat(inputYHash, _currentBlendInput.y);
        _animator.SetFloat(inputMagnitudeHash, _currentBlendInput.magnitude);
    }
}