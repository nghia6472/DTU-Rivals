using UnityEngine;
using Photon.Pun;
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

    [Header("Sensitivity Settings")]
    [Tooltip("Normal Sensitivity")]
    [SerializeField] private float normalSensitivity = 1.0f;
    [Tooltip("Aim Sensitivity")]
    [SerializeField] private float aimSensitivity = 0.5f;

    [Header("Input Names")]
    [SerializeField] private string aimActionName = "Aim";
    [SerializeField] private string shootActionName = "Shoot";

    [Header("Aiming Config")]
    [SerializeField] private LayerMask aimColliderLayerMask = new LayerMask();
    [SerializeField] private Transform debugTransform;

    [Header("Shooting Config")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform spawnBulletPosition;
    [SerializeField] private float bulletSpeed = 150f;
    [SerializeField] private float fireRate = 0.15f;

    private PlayerInput _playerInput;
    private InputAction _aimAction;
    private InputAction _shootAction;
    private CinemachineInputAxisController _inputAxisController;
    
    private float _nextFireTime = 0f;

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
    }

    private void Start()
    {
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.OfflineMode = true;
            PhotonNetwork.JoinRandomRoom();
        }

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
            // Setup Aim Input
            _aimAction = _playerInput.actions[aimActionName];
            if (_aimAction != null && !_aimAction.enabled) 
                _aimAction.Enable();

            // Setup Shoot Input
            _shootAction = _playerInput.actions[shootActionName];
            if (_shootAction != null && !_shootAction.enabled)
                _shootAction.Enable();
        }

        SetupCamera();
    }

    private void SetupCamera()
    {
        if (thirdPersonCamera != null)
        {
            thirdPersonCamera.gameObject.SetActive(true); 
            var priority = thirdPersonCamera.Priority;
            priority.Value = 20;
            thirdPersonCamera.Priority = priority;

            _inputAxisController = thirdPersonCamera.GetComponent<CinemachineInputAxisController>();
            
            if (_inputAxisController == null)
            {
                Debug.LogWarning("Không tìm thấy CinemachineInputAxisController trên Camera.");
            }
        }
    }

    private void Update()
    {
        if (!photonView.IsMine) return;
        if (thirdPersonCamera == null) return;

        HandleCursor();
        HandleZoomAndSensitivity();
        HandleRotation();
        HandleShooting();
    }

    private void HandleCursor()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private void HandleZoomAndSensitivity()
    {
        bool isAiming = _aimAction != null && _aimAction.IsPressed();
        float targetFOV = isAiming ? aimFOV : normalFOV;

        var lens = thirdPersonCamera.Lens;
        lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFOV, Time.deltaTime * zoomSpeed);
        thirdPersonCamera.Lens = lens;

        if (_inputAxisController != null)
        {
            float targetSensitivity = isAiming ? aimSensitivity : normalSensitivity;
            foreach (var controller in _inputAxisController.Controllers)
            {
                controller.Input.Gain = targetSensitivity;
            }
        }
    }

    private Vector3 GetMouseWorldPosition()
    {
        Vector2 screenCenterPoint = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Ray ray = Camera.main.ScreenPointToRay(screenCenterPoint);
        
        if (Physics.Raycast(ray, out RaycastHit raycastHit, 999f, aimColliderLayerMask))
        {
            if (debugTransform != null) debugTransform.position = raycastHit.point;
            return raycastHit.point;
        }
        else
        {
            Vector3 farPoint = ray.GetPoint(100f);
            if (debugTransform != null) debugTransform.position = farPoint;
            return farPoint;
        }
    }

    private void HandleRotation()
    {
        Vector3 mouseWorldPosition = GetMouseWorldPosition();
        
        Vector3 worldAimTarget = mouseWorldPosition;
        worldAimTarget.y = transform.position.y;
            
        Vector3 aimDirection = (worldAimTarget - transform.position).normalized;
        
        if (aimDirection != Vector3.zero)
        {
            transform.forward = Vector3.Lerp(transform.forward, aimDirection, Time.deltaTime * 20f);
        }
    }

    private void HandleShooting()
    {
        if (_shootAction != null && _shootAction.IsPressed())
        {
            if (Time.time >= _nextFireTime)
            {
                _nextFireTime = Time.time + fireRate;
                Shoot();
            }
        }
    }

    private void Shoot()
    {
        if (bulletPrefab == null || spawnBulletPosition == null) return;

        Vector3 targetPoint = GetMouseWorldPosition();
        Vector3 aimDirection = (targetPoint - spawnBulletPosition.position).normalized;

        photonView.RPC("SpawnBulletRPC", RpcTarget.All, spawnBulletPosition.position, aimDirection);
    }

    [PunRPC]
    public void SpawnBulletRPC(Vector3 spawnPos, Vector3 direction, PhotonMessageInfo info)
    {
        GameObject bulletObj = BulletPool.Instance.GetBullet();
        
        bulletObj.transform.position = spawnPos;
        bulletObj.transform.rotation = Quaternion.LookRotation(direction);
        
        bulletObj.SetActive(true);

        Collider playerCollider = GetComponent<Collider>();
        Collider bulletCollider = bulletObj.GetComponent<Collider>();
        if (playerCollider != null && bulletCollider != null)
        {
            Physics.IgnoreCollision(playerCollider, bulletCollider);
        }

        PfBullet bulletScript = bulletObj.GetComponent<PfBullet>();
        if (bulletScript != null)
        {
            float lag = (float)(PhotonNetwork.Time - info.SentServerTime);
            bulletScript.Initialize(direction, bulletSpeed, lag);
        }
    }
}