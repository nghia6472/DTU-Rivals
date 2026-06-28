using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun;

[DefaultExecutionOrder(-2)]
public class PlayerLocomotionInput : MonoBehaviourPun 
{
    #region Class Variables
    [Header("Settings")]
    [SerializeField] private bool holdToSprint = true;

    public Vector2 MovementInput { get; private set; }
    public Vector2 LookInput { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool SprintToggledOn { get; private set; }
    public bool WalkToggledOn { get; private set; }
    public bool AimPressed { get; private set; }

    private PlayerInput _playerInput;
    private InputAction _aimAction;
    private InputAction _sprintAction;
    #endregion

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
    }

    private void Start()
    {
        if (_playerInput != null)
        {
            _aimAction = _playerInput.actions["Aim"];
            _sprintAction = _playerInput.actions["Sprint"];
        }
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        if (_aimAction != null)
        {
            AimPressed = _aimAction.IsPressed();
        }

        if (_sprintAction != null && holdToSprint)
        {
            SprintToggledOn = _sprintAction.IsPressed();
        }
    }

    private void LateUpdate()
    {
        JumpPressed = false;
    }

    #region Input Callbacks

    public void OnMove(InputValue value)
    {
        if (!photonView.IsMine) return;
        MovementInput = value.Get<Vector2>();
    }

    public void OnLook(InputValue value)
    {
        if (!photonView.IsMine) return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            LookInput = Vector2.zero;
            return;
        }

        LookInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (!photonView.IsMine) return;
        if (value.isPressed) JumpPressed = true;
    }

    public void OnWalk(InputValue value)
    {
        if (!photonView.IsMine) return;
        if (value.isPressed) WalkToggledOn = !WalkToggledOn;
    }

    public void OnSprint(InputValue value)
    {
        if (!photonView.IsMine) return;
        if (!holdToSprint && value.isPressed)
        {
            SprintToggledOn = !SprintToggledOn;
        }
    }

    #endregion
}