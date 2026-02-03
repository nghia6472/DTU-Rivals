using UnityEngine;
using Photon.Pun;
using Unity.Cinemachine; 
using UnityEngine.InputSystem;
using UnityEngine.Animations;

[RequireComponent(typeof(ScopeController))]
[RequireComponent(typeof(CameraSensitivityController))]
[RequireComponent(typeof(InventoryController))]
public class ThirdPersonShooterController : MonoBehaviourPunCallbacks
{
    [Header("Input Names")]
    [SerializeField] private string aimActionName = "Aim";
    [SerializeField] private string shootActionName = "Shoot";

    [Header("Aiming Config")]
    [SerializeField] private LayerMask aimColliderLayerMask = new LayerMask();

    [Header("True ADS Rotation")]
    [Tooltip("Kéo xương Spine (Spine1 hoặc Spine2) vào đây để nhìn lên xuống")]
    [SerializeField] private Transform spineBone; 
    
    [Tooltip("Góc ngước lên/xuống tối đa")]
    [SerializeField] private float lookLimitV = 60f;
    
    private float _spineRotationX = 0f; 

    private PlayerInput _playerInput;
    private InputAction _aimAction;
    private InputAction _shootAction;
    private CameraSensitivityController _sensitivityController;
    private ScopeController _scopeController;
    private InventoryController _inventoryController;
    private Animator _animator; 
    
    private float _nextFireTime = 0f;
    private int _animIDIsShooting;

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        _animator = GetComponent<Animator>();
        _sensitivityController = GetComponent<CameraSensitivityController>();
        _scopeController = GetComponent<ScopeController>();
        _inventoryController = GetComponent<InventoryController>();

        if (_animator != null)
        {
            _animIDIsShooting = Animator.StringToHash("IsShooting");
        }
    }

    private void Start()
    {
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.OfflineMode = true;
            PhotonNetwork.JoinRandomRoom();
        }

        if (photonView.IsMine)
        {
            _inventoryController.Init(0);
        }

        if (!photonView.IsMine)
        {
            if (_scopeController != null) _scopeController.enabled = false;
            var cams = GetComponentsInChildren<Unity.Cinemachine.CinemachineCamera>(true);
            foreach (var cam in cams) cam.gameObject.SetActive(false);
            return;
        }

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        if (_playerInput != null)
        {
            _aimAction = _playerInput.actions[aimActionName];
            if (_aimAction != null && !_aimAction.enabled) _aimAction.Enable();

            _shootAction = _playerInput.actions[shootActionName];
            if (_shootAction != null && !_shootAction.enabled) _shootAction.Enable();
        }
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        HandleCursor();
        HandleWeaponSwitching();
        HandleAimingLogic();
        HandleRotation(); 
        HandleShooting();
        HandleAnimation();
        UpdateScopePosition();
    }

    private void LateUpdate()
    {
        if (!photonView.IsMine) return;
        bool isAiming = _scopeController != null && _scopeController.IsAiming;
        
        if (isAiming && spineBone != null)
        {
            spineBone.Rotate(Vector3.right, _spineRotationX, Space.Self);
        }

        if (_scopeController != null)
        {
            _scopeController.UpdateCameraPosition();
        }
    }

    private void UpdateScopePosition()
    {
        WeaponController currentWeapon = _inventoryController.GetCurrentWeapon();
        if (currentWeapon != null && _scopeController != null)
        {
            _scopeController.UpdateScopeTarget(currentWeapon.sightPosition);
        }
    }

    private void HandleWeaponSwitching()
    {
        float scroll = Mouse.current.scroll.y.ReadValue();
        if (scroll > 0) _inventoryController.EquipNext();
        else if (scroll < 0) _inventoryController.EquipPrevious();
    }

    private void HandleAnimation()
    {
        if (_animator == null) return;  

        bool isAiming = _aimAction != null && _aimAction.IsPressed();
        bool isShootingInput = _shootAction != null && _shootAction.IsPressed();

        float animSpeed = 10f;
        float targetWeight = (isAiming || isShootingInput) ? 1f : 0f;
        _animator.SetLayerWeight(1, Mathf.Lerp(_animator.GetLayerWeight(1), targetWeight, Time.deltaTime * animSpeed));

        bool playRifleRun = isShootingInput && !isAiming;

        _animator.SetBool("IsShooting", playRifleRun);
    }

    private void HandleCursor()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private void HandleAimingLogic()
    {
        bool isAimingInput = _aimAction != null && _aimAction.IsPressed();
        if (_scopeController != null) _scopeController.ToggleScope(isAimingInput);
        if (_sensitivityController != null) _sensitivityController.UpdateSensitivity(isAimingInput);
    }

    private Vector3 GetMouseWorldPosition()
    {
        Vector2 screenCenterPoint = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Ray ray = Camera.main.ScreenPointToRay(screenCenterPoint);
        if (Physics.Raycast(ray, out RaycastHit raycastHit, 999f, aimColliderLayerMask)) return raycastHit.point;
        else return ray.GetPoint(100f);
    }

    private void HandleRotation()
    {
        bool isAiming = _scopeController != null && _scopeController.IsAiming;

        if (isAiming)
        {
            float sensitivity = _sensitivityController != null ? _sensitivityController.GetAimSensitivity() : 0.5f;
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            float rotationY = mouseDelta.x * sensitivity;
            transform.Rotate(Vector3.up, rotationY);

            _spineRotationX -= mouseDelta.y * sensitivity;
            _spineRotationX = Mathf.Clamp(_spineRotationX, -lookLimitV, lookLimitV);
        }
        else
        {
            _spineRotationX = Mathf.Lerp(_spineRotationX, 0f, Time.deltaTime * 10f);

            Vector3 mouseWorldPosition = GetMouseWorldPosition();
            Vector3 worldAimTarget = mouseWorldPosition;
            worldAimTarget.y = transform.position.y;
            Vector3 aimDirection = (worldAimTarget - transform.position).normalized;

            if (aimDirection != Vector3.zero)
            {
                transform.forward = Vector3.Lerp(transform.forward, aimDirection, Time.deltaTime * 20f);
            }
        }
    }

    private void HandleShooting()
    {
        WeaponController currentWeapon = _inventoryController.GetCurrentWeapon();
        if (currentWeapon == null) return;

        if (_shootAction != null && _shootAction.IsPressed())
        {
            if (Time.time >= _nextFireTime)
            {
                _nextFireTime = Time.time + currentWeapon.fireRate;
                Shoot(currentWeapon);
            }
        }
    }

    private void Shoot(WeaponController weapon)
    {
        if (weapon.bulletPrefab == null || weapon.spawnBulletPosition == null) return;

        Vector3 targetPoint = GetMouseWorldPosition();
        Vector3 aimDirection = (targetPoint - weapon.spawnBulletPosition.position).normalized;

        photonView.RPC("SpawnBulletRPC", RpcTarget.All, weapon.spawnBulletPosition.position, aimDirection, weapon.bulletSpeed);
    }

    [PunRPC]
    public void SpawnBulletRPC(Vector3 spawnPos, Vector3 direction, float speed, PhotonMessageInfo info)
    {
        GameObject bulletObj = BulletPool.Instance.GetBullet();
        bulletObj.transform.position = spawnPos;
        bulletObj.transform.rotation = Quaternion.LookRotation(direction);
        bulletObj.SetActive(true);

        Collider playerCollider = GetComponent<Collider>();
        Collider bulletCollider = bulletObj.GetComponent<Collider>();
        if (playerCollider != null && bulletCollider != null) Physics.IgnoreCollision(playerCollider, bulletCollider);

        PfBullet bulletScript = bulletObj.GetComponent<PfBullet>();
        if (bulletScript != null)
        {
            float lag = (float)(PhotonNetwork.Time - info.SentServerTime);
            bulletScript.Initialize(direction, speed, lag);
        }
    }

    private void OnAnimatorIK(int layerIndex)
    {
        WeaponController currentWeapon = _inventoryController.GetCurrentWeapon();
        if (currentWeapon == null || currentWeapon.gripLocation == null || _animator == null) return;

        _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
        _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 1f);
        _animator.SetIKPosition(AvatarIKGoal.LeftHand, currentWeapon.gripLocation.position);
        _animator.SetIKRotation(AvatarIKGoal.LeftHand, currentWeapon.gripLocation.rotation);
    }
}