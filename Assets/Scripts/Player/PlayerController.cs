using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun; 

[DefaultExecutionOrder(-1)]
public class PlayerController : MonoBehaviourPun 
    {
        #region Class Variables
        [Header("Components")]
        [SerializeField] private CharacterController _characterController;
        [SerializeField] private Camera _playerCamera;
        public float RotationMismatch { get; private set; } = 0f;
        public bool IsRotatingToTarget { get; private set; } = false;

        [Header("Base Movement")]
        public float walkAcceleration = 25f;
        public float walkSpeed = 2f;
        public float runAcceleration = 35f;
        public float runSpeed = 4f;
        public float sprintAcceleration = 50f;
        public float sprintSpeed = 7f;
        public float inAirAcceleration = 25f;
        public float drag = 20f;
        public float inAirDrag = 5f;
        public float gravity = 25f;
        public float terminalVelocity = 50f;
        public float jumpSpeed = 0.8f;
        public float movingThreshold = 0.01f;

        [Header("Animation")]
        public float playerModelRotationSpeed = 10f;
        public float rotateToTargetTime = 0.67f;

        [Header("Camera Settings")]
        public float lookSenseH = 0.1f;
        public float lookSenseV = 0.1f;
        public float lookLimitV = 89f;

        [Header("Camera Smoothing")]
        public float smoothInputSpeed = 0.05f; 
        
        private Vector2 _currentSmoothInputVector;
        private Vector2 _smoothInputVelocity;

        [Header("Environment Details")]
        [SerializeField] private LayerMask _groundLayers;
        private PlayerLocomotionInput _playerLocomotionInput;
        private PlayerState _playerState;

        private Vector2 _cameraRotation = Vector2.zero;
        private Vector2 _playerTargetRotation = Vector2.zero;

        private bool _jumpedLastFrame = false;
        private bool _isRotatingClockwise = false;
        private float _rotatingToTargetTimer = 0f;
        private float _verticalVelocity = 0f;
        private float _antiBump;
        private float _stepOffset;

        private PlayerMovementState _lastMovementState = PlayerMovementState.Falling;
        #endregion

        #region Startup
        private void Awake()
        {
            _playerLocomotionInput = GetComponent<PlayerLocomotionInput>();
            _playerState = GetComponent<PlayerState>();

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
        #endregion

        #region Update Logic
        private void Update()
        {
            if (!photonView.IsMine) return;

            UpdateMovementState();
            HandleVerticalMovement();
            HandleLateralMovement();
        }

        private void UpdateMovementState() 
        {
             _lastMovementState = _playerState.CurrentPlayerMovementState;
             bool canRun = CanRun();
             
             Vector2 input = GameManager.isMatchStarted ? _playerLocomotionInput.MovementInput : Vector2.zero;
             
             bool isMovementInput = input != Vector2.zero;            
             bool isMovingLaterally = IsMovingLaterally();                                                
             bool isSprinting = _playerLocomotionInput.SprintToggledOn && isMovingLaterally;          
             bool isWalking = isMovingLaterally && (!canRun || _playerLocomotionInput.WalkToggledOn); 
             bool isGrounded = IsGrounded();

             PlayerMovementState lateralState = isWalking ? PlayerMovementState.Walking :
                                                isSprinting ? PlayerMovementState.Sprinting :
                                                isMovingLaterally || isMovementInput ? PlayerMovementState.Running : PlayerMovementState.Idling;

             if (!GameManager.isMatchStarted) 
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

            if (_playerLocomotionInput.JumpPressed && isGrounded && GameManager.isMatchStarted)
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

            float lateralAcceleration = !isGrounded ? inAirAcceleration : isWalking ? walkAcceleration : isSprinting ? sprintAcceleration : runAcceleration;
            float clampLateralMagnitude = !isGrounded ? sprintSpeed : isWalking ? walkSpeed : isSprinting ? sprintSpeed : runSpeed;

            Vector3 cameraForwardXZ = new Vector3(_playerCamera.transform.forward.x, 0f, _playerCamera.transform.forward.z).normalized;
            Vector3 cameraRightXZ = new Vector3(_playerCamera.transform.right.x, 0f, _playerCamera.transform.right.z).normalized;
            
            Vector2 movementInput = _playerLocomotionInput.MovementInput;

            if (!GameManager.isMatchStarted)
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
        #endregion

        #region Late Update Logic
        private void LateUpdate()
        {
            if (!photonView.IsMine) return;

            UpdateCameraRotation();
        }

        private void UpdateCameraRotation()
        {
            if (_playerLocomotionInput.AimPressed) 
            {
                _cameraRotation.x = _playerCamera.transform.rotation.eulerAngles.y;
                _cameraRotation.y = _playerCamera.transform.rotation.eulerAngles.x;
                if (_cameraRotation.y > 180) _cameraRotation.y -= 360;
                
                _playerTargetRotation.x = transform.eulerAngles.y;
                return; 
            }

            Vector2 targetInput = _playerLocomotionInput.LookInput;

            _currentSmoothInputVector = Vector2.SmoothDamp(
                _currentSmoothInputVector, 
                targetInput, 
                ref _smoothInputVelocity, 
                smoothInputSpeed
            );

            _cameraRotation.x += lookSenseH * _currentSmoothInputVector.x;
            _cameraRotation.y = Mathf.Clamp(_cameraRotation.y - lookSenseV * _currentSmoothInputVector.y, -lookLimitV, lookLimitV);

            _playerTargetRotation.x += transform.eulerAngles.x + lookSenseH * _currentSmoothInputVector.x;

            float rotationTolerance = 90f;
            bool isIdling = _playerState.CurrentPlayerMovementState == PlayerMovementState.Idling;
            IsRotatingToTarget = _rotatingToTargetTimer > 0;

            if (!isIdling)
            {
                RotatePlayerToTarget();
            }
            else if (Mathf.Abs(RotationMismatch) > rotationTolerance || IsRotatingToTarget)
            {
                UpdateIdleRotation(rotationTolerance);
            }

            _playerCamera.transform.rotation = Quaternion.Euler(_cameraRotation.y, _cameraRotation.x, 0f);

            Vector3 camForwardProjectedXZ = new Vector3(_playerCamera.transform.forward.x, 0f, _playerCamera.transform.forward.z).normalized;
            Vector3 crossProduct = Vector3.Cross(transform.forward, camForwardProjectedXZ);
            float sign = Mathf.Sign(Vector3.Dot(crossProduct, transform.up));
            RotationMismatch = sign * Vector3.Angle(transform.forward, camForwardProjectedXZ);
        }

        private void UpdateIdleRotation(float rotationTolerance)
        {
            if (Mathf.Abs(RotationMismatch) > rotationTolerance)
            {
                _rotatingToTargetTimer = rotateToTargetTime;
                _isRotatingClockwise = RotationMismatch > rotationTolerance;
            }
            _rotatingToTargetTimer -= Time.deltaTime;
            if (_isRotatingClockwise && RotationMismatch > 0f || !_isRotatingClockwise && RotationMismatch < 0f)
            {
                RotatePlayerToTarget();
            }
        }

        private void RotatePlayerToTarget()
        {
            Quaternion targetRotationX = Quaternion.Euler(0f, _playerTargetRotation.x, 0f);
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotationX, playerModelRotationSpeed * Time.deltaTime);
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
            return _playerLocomotionInput.MovementInput.y >= Mathf.Abs(_playerLocomotionInput.MovementInput.x);
        }
        #endregion
    }