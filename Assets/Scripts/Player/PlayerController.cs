using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun; 

[DefaultExecutionOrder(-1)]
public class PlayerController : MonoBehaviourPun 
{
    [Header("Components")]
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private Camera _playerCamera;
    public float RotationMismatch { get; private set; } = 0f;
    public bool IsRotatingToTarget { get; private set; } = false;

    [Header("Base Movement")]
    public float walkAcceleration = 25f;
    public float walkSpeed = 1.5f;
    public float runAcceleration = 35f;
    public float runSpeed = 4f;
    public float sprintAcceleration = 50f;
    public float sprintSpeed = 6f;
    public float inAirAcceleration = 25f;
    public float drag = 20f;
    public float inAirDrag = 5f;
    public float gravity = 35f;
    public float terminalVelocity = 50f;
    public float jumpSpeed = 1.5f;
    public float movingThreshold = 0.01f;

    [Header("Speed Modifiers")]
    public float unarmedSpeedMultiplier = 1.2f; 
    public float aimSpeedMultiplier = 0.5f;

    [Header("Animation")]
    public float playerModelRotationSpeed = 15f;
    public float rotationTolerance = 60f;

    [Header("Camera Settings")]
    public float lookSenseH = 0.1f;
    public float lookSenseV = 0.1f;
    public float lookLimitV = 89f;
    public float smoothInputSpeed = 0.05f; 
    
    private Vector2 _currentSmoothInputVector;
    private Vector2 _smoothInputVelocity;

    [Header("Environment Details")]
    [SerializeField] private LayerMask _groundLayers;
    private PlayerLocomotionInput _playerLocomotionInput;
    private PlayerState _playerState;
    private ThirdPersonShooterController _shooterController;
    private InventoryController _inventoryController; 
    private Animator _animator;

    private Vector2 _cameraRotation = Vector2.zero;
    private Vector2 _playerTargetRotation = Vector2.zero;

    private bool _jumpedLastFrame = false;
    private float _verticalVelocity = 0f;
    private float _antiBump;
    private float _stepOffset;

    private PlayerMovementState _lastMovementState = PlayerMovementState.Falling;
    
    private Vector3 _dummyCameraOffset;

    private void Awake()
    {
        _playerLocomotionInput = GetComponent<PlayerLocomotionInput>();
        _playerState = GetComponent<PlayerState>();
        _shooterController = GetComponent<ThirdPersonShooterController>();
        _inventoryController = GetComponent<InventoryController>();
        _animator = GetComponent<Animator>();

        _antiBump = sprintSpeed;
        _stepOffset = _characterController.stepOffset;

        if (!photonView.IsMine)
        {
            if (_playerCamera != null)
            {
                _playerCamera.enabled = false;
                AudioListener listener = _playerCamera.GetComponent<AudioListener>();
                if (listener != null) listener.enabled = false;
            }
        }
    }

    private void Start()
    {
        if (!photonView.IsMine) return;

        _cameraRotation.x = transform.eulerAngles.y;
        _playerTargetRotation.x = transform.eulerAngles.y;

        if (_playerCamera != null)
        {
            _dummyCameraOffset = _playerCamera.transform.localPosition;
            
            _playerCamera.transform.SetParent(null);
            
            _playerCamera.transform.rotation = Quaternion.Euler(_cameraRotation.y, _cameraRotation.x, 0f);
        }
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        UpdateMovementState();
        HandleVerticalMovement();
        HandleLateralMovement();
        UpdateCameraRotation(); 
    }

    private void LateUpdate()
    {
        if (!photonView.IsMine) return;

        if (_playerCamera != null)
        {
            _playerCamera.transform.position = transform.position + Vector3.up * _dummyCameraOffset.y;
            
            _playerCamera.transform.rotation = Quaternion.Euler(_cameraRotation.y, _cameraRotation.x, 0f);
        }
    }

    private void UpdateMovementState() 
    {
         _lastMovementState = _playerState.CurrentPlayerMovementState;
         bool canRun = CanRun();
         bool isInteracting = _shooterController != null && _shooterController.isInteractingWithBomb;
         bool isAiming = _playerLocomotionInput.AimPressed;
         
         Vector2 input = (GameManager.isMatchStarted && !isInteracting) ? _playerLocomotionInput.MovementInput : Vector2.zero;
         
         bool isMovementInput = input != Vector2.zero;            
         bool isMovingLaterally = IsMovingLaterally();                                                
         bool isSprinting = _playerLocomotionInput.SprintToggledOn && isMovingLaterally && input.y > 0 && !isAiming;          
         bool isWalking = isMovingLaterally && (_playerLocomotionInput.WalkToggledOn || isAiming); 
         bool isGrounded = IsGrounded();

         PlayerMovementState lateralState = isWalking ? PlayerMovementState.Walking :
                                            isSprinting ? PlayerMovementState.Sprinting :
                                            isMovingLaterally || isMovementInput ? PlayerMovementState.Running : PlayerMovementState.Idling;

         if (!GameManager.isMatchStarted || isInteracting) 
         {
             lateralState = PlayerMovementState.Idling;
         }

         _playerState.SetPlayerMovementState(lateralState);

         if ((!isGrounded || _jumpedLastFrame) && _characterController.velocity.y > 0f)
         {
             _playerState.SetPlayerMovementState(PlayerMovementState.Jumping);
             _jumpedLastFrame = false;
             _characterController.stepOffset = 0f;
         }
         else if ((!isGrounded || _jumpedLastFrame) && _characterController.velocity.y <= 0f)
         {
             _playerState.SetPlayerMovementState(PlayerMovementState.Falling);
             _jumpedLastFrame = false;
             _characterController.stepOffset = 0f;
         }
         else
         {
             _characterController.stepOffset = _stepOffset;
         }
    }
    
    private void HandleVerticalMovement()
    {
        bool isGrounded = _playerState.InGroundedState();
        _verticalVelocity -= gravity * Time.deltaTime;
        if (isGrounded && _verticalVelocity < 0) _verticalVelocity = -_antiBump;

        bool isInteracting = _shooterController != null && _shooterController.isInteractingWithBomb;

        if (_playerLocomotionInput.JumpPressed && isGrounded && GameManager.isMatchStarted && !isInteracting)
        {
            _verticalVelocity += Mathf.Sqrt(jumpSpeed * 3 * gravity);
            _jumpedLastFrame = true;
        }
        if (_playerState.IsStateGroundedState(_lastMovementState) && !isGrounded) _verticalVelocity += _antiBump;
        if (Mathf.Abs(_verticalVelocity) > Mathf.Abs(terminalVelocity)) _verticalVelocity = -1f * Mathf.Abs(terminalVelocity);
    }

    private void HandleLateralMovement()
    {
        bool isSprinting = _playerState.CurrentPlayerMovementState == PlayerMovementState.Sprinting;
        bool isGrounded = _playerState.InGroundedState();
        bool isWalking = _playerState.CurrentPlayerMovementState == PlayerMovementState.Walking;
        bool isInteracting = _shooterController != null && _shooterController.isInteractingWithBomb;
        bool isAiming = _playerLocomotionInput.AimPressed;

        float speedMultiplier = 1f;
        if (_inventoryController != null)
        {
            WeaponController currentWeapon = _inventoryController.GetCurrentWeapon();
            if (currentWeapon != null && currentWeapon.weaponName == "Hands")
            {
                speedMultiplier = unarmedSpeedMultiplier;
            }
        }

        if (isAiming)
        {
            speedMultiplier *= aimSpeedMultiplier;
        }

        float lateralAcceleration = (!isGrounded ? inAirAcceleration : isWalking ? walkAcceleration : isSprinting ? sprintAcceleration : runAcceleration) * speedMultiplier;
        float clampLateralMagnitude = (!isGrounded ? sprintSpeed : isWalking ? walkSpeed : isSprinting ? sprintSpeed : runSpeed) * speedMultiplier;

        Vector3 cameraForwardXZ = new Vector3(_playerCamera.transform.forward.x, 0f, _playerCamera.transform.forward.z).normalized;
        Vector3 cameraRightXZ = new Vector3(_playerCamera.transform.right.x, 0f, _playerCamera.transform.right.z).normalized;
        
        Vector2 movementInput = _playerLocomotionInput.MovementInput;

        if (!GameManager.isMatchStarted || isInteracting)
        {
            movementInput = Vector2.zero;
        }

        Vector3 movementDirection = cameraRightXZ * movementInput.x + cameraForwardXZ * movementInput.y;

        Vector3 movementDelta = movementDirection * lateralAcceleration * Time.deltaTime;
        Vector3 newVelocity = _characterController.velocity + movementDelta;

        float dragMagnitude = isGrounded ? drag : inAirDrag;
        Vector3 currentDrag = newVelocity.normalized * dragMagnitude * Time.deltaTime;
        newVelocity = (newVelocity.magnitude > dragMagnitude * Time.deltaTime) ? newVelocity - currentDrag : Vector3.zero;
        newVelocity = Vector3.ClampMagnitude(new Vector3(newVelocity.x, 0f, newVelocity.z), clampLateralMagnitude);
        
        newVelocity.y += _verticalVelocity;
        newVelocity = !isGrounded ? HandleSteepWalls(newVelocity) : newVelocity;

        if (!GameManager.isMatchStarted || isInteracting)
        {
            newVelocity.x = 0f;
            newVelocity.z = 0f;
        }

        _characterController.Move(newVelocity * Time.deltaTime);
    }
    
    private Vector3 HandleSteepWalls(Vector3 velocity)
    {
        Vector3 normal = CharacterControllerUtils.GetNormalWithSphereCast(_characterController, _groundLayers);
        float angle = Vector3.Angle(normal, Vector3.up);
        bool validAngle = angle <= _characterController.slopeLimit;
        if (!validAngle && _verticalVelocity < 0f) velocity = Vector3.ProjectOnPlane(velocity, normal);
        return velocity;
    }

    private void UpdateCameraRotation()
    {
        Vector2 targetInput = _playerLocomotionInput.LookInput;

        _currentSmoothInputVector = Vector2.SmoothDamp(
            _currentSmoothInputVector, 
            targetInput, 
            ref _smoothInputVelocity, 
            smoothInputSpeed
        );

        _cameraRotation.x += lookSenseH * _currentSmoothInputVector.x;
        if (_shooterController != null) _cameraRotation.x += _shooterController.HorizontalRecoilDelta;
        _cameraRotation.y = Mathf.Clamp(_cameraRotation.y - lookSenseV * _currentSmoothInputVector.y, -lookLimitV, lookLimitV);
        _playerCamera.transform.rotation = Quaternion.Euler(_cameraRotation.y, _cameraRotation.x, 0f);

        Vector3 camForwardProjectedXZ = new Vector3(_playerCamera.transform.forward.x, 0f, _playerCamera.transform.forward.z).normalized;
        
        Vector3 playerForwardStable = transform.forward; 
        Vector3 crossProduct = Vector3.Cross(playerForwardStable, camForwardProjectedXZ);
        float sign = Mathf.Sign(Vector3.Dot(crossProduct, transform.up));
        RotationMismatch = sign * Vector3.Angle(playerForwardStable, camForwardProjectedXZ);

        bool isIdling = _playerState.CurrentPlayerMovementState == PlayerMovementState.Idling;
        bool isAiming = _playerLocomotionInput.AimPressed;
        bool isShooting = _shooterController != null && _shooterController.isShooting_Synced; 

        if (isAiming || isShooting) 
        {
            _playerTargetRotation.x = _cameraRotation.x;
            Quaternion targetRotation = Quaternion.Euler(0f, _playerTargetRotation.x, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, playerModelRotationSpeed * 3f * Time.deltaTime);
            IsRotatingToTarget = false;
        }
        else if (!isIdling)
        {
            Vector2 moveInput = _playerLocomotionInput.MovementInput;
            if (moveInput != Vector2.zero)
            {
                float targetAngle = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg + _cameraRotation.x;
                _playerTargetRotation.x = targetAngle;
                RotatePlayerToTarget();
            }
            IsRotatingToTarget = false;
        }
        else
        {
            if (Mathf.Abs(RotationMismatch) > rotationTolerance)
            {
                if (!IsRotatingToTarget && _animator != null)
                {
                    if (RotationMismatch > 0)
                        _animator.SetTrigger("TurnRight");
                    else
                        _animator.SetTrigger("TurnLeft");
                }

                IsRotatingToTarget = true;
                _playerTargetRotation.x = _cameraRotation.x;
            }

            if (IsRotatingToTarget)
            {
                RotatePlayerToTarget();
                
                if (Mathf.Abs(RotationMismatch) < 2f)
                {
                    IsRotatingToTarget = false;
                }
            }
        }
    }

    private void RotatePlayerToTarget()
    {
        Quaternion targetRotationX = Quaternion.Euler(0f, _playerTargetRotation.x, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotationX, playerModelRotationSpeed * Time.deltaTime);
    }

    private bool IsMovingLaterally()
    {
        Vector3 lateralVelocity = new Vector3(_characterController.velocity.x, 0f, _characterController.velocity.y);
        return lateralVelocity.magnitude > movingThreshold;
    }

    private bool IsGrounded()
    {
        return _playerState.InGroundedState() ? IsGroundedWhileGrounded() : IsGroundedWhileAirborne();
    }

    private bool IsGroundedWhileGrounded()
    {
        Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - _characterController.radius, transform.position.z);
        bool grounded = Physics.CheckSphere(spherePosition, _characterController.radius, _groundLayers, QueryTriggerInteraction.Ignore);
        return grounded;
    }

    private bool IsGroundedWhileAirborne()
    {
        Vector3 normal = CharacterControllerUtils.GetNormalWithSphereCast(_characterController, _groundLayers);
        float angle = Vector3.Angle(normal, Vector3.up);
        bool validAngle = angle <= _characterController.slopeLimit;
        return _characterController.isGrounded && validAngle;
    }

    private bool CanRun()
    {
        return true;
    }
}