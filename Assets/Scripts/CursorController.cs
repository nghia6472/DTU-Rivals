using UnityEngine;
using UnityEngine.InputSystem;

public class CursorController : MonoBehaviour
{
    public static CursorController Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Khóa và ẩn chuột")]
    public bool lockOnStart = true;

    private bool _isGameWantLocked = true;

    private void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;

            _isGameWantLocked = lockOnStart;
            UpdateCursorState();
        }
        else 
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ToggleCursor();
        }

        if (_isGameWantLocked && !IsCursorLocked() && Mouse.current.leftButton.wasPressedThisFrame)
        {
            UpdateCursorState();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            UpdateCursorState();
        }
        else
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    /// <summary>
    /// </summary>
    public void SetCursorState(bool lockCursor)
    {
        _isGameWantLocked = lockCursor;
        UpdateCursorState();
    }

    /// <summary>
    /// </summary>
    public void ToggleCursor()
    {
        _isGameWantLocked = !_isGameWantLocked;
        UpdateCursorState();
    }

    private void UpdateCursorState()
    {
        if (_isGameWantLocked)
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
        else
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    public bool IsCursorLocked()
    {
        return Cursor.lockState == CursorLockMode.Locked;
    }
}