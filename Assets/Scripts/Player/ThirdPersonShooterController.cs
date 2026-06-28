using UnityEngine;
using Photon.Pun;
using Unity.Cinemachine; 
using UnityEngine.InputSystem;
using UnityEngine.Animations;
using System.Collections;
using TMPro;
using UnityEngine.UI;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[RequireComponent(typeof(ScopeController))]
[RequireComponent(typeof(CameraSensitivityController))]
[RequireComponent(typeof(InventoryController))]
public class ThirdPersonShooterController : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Input Names")]
    [SerializeField] private string aimActionName = "Aim";
    [SerializeField] private string shootActionName = "Shoot";

    [Header("Aiming Config")]
    [SerializeField] private LayerMask aimColliderLayerMask = new LayerMask();

    [Header("True ADS Rotation")]
    [SerializeField] private Transform spineBone;
    public Transform SpineBone => spineBone; 

    [Header("ADS Style")]
    [SerializeField] private Transform rightHandAimTarget;

    [Header("Ammo UI")]
    public TMP_Text currentAmmoText;
    public TMP_Text totalAmmoText;
    public Image weaponIconDisplay;
    
    private bool _isReloading = false;
    public bool isInteractingWithBomb { get; private set; } = false;
    [SerializeField] private float lookLimitV = 60f;
    
    private float _spineRotationX = 0f;
    private float _targetSpineRotationX = 0f; 
    private bool _wasAiming = false; 

    private PlayerInput _playerInput;
    private InputAction _aimAction;
    private InputAction _shootAction;
    private CameraSensitivityController _sensitivityController;
    private ScopeController _scopeController;
    private InventoryController _inventoryController;
    private Animator _animator;
    private RecoilSystem _recoilSystem;
    private AudioSource _audioSource;
    private CharacterController _cc; 
    
    private float _nextFireTime = 0f;
    private int _animIDIsRifleShooting;
    private int _animIDIsPistolShooting; 
    
    private float _ikWeightSmooth = 0f;

    public bool isAiming_Synced = false;
    public bool isShooting_Synced = false; 
    
    public float HorizontalRecoilDelta { get; private set; } 

    public float GetSpineRotation() { return _spineRotationX; }

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        _animator = GetComponent<Animator>();
        _sensitivityController = GetComponent<CameraSensitivityController>();
        _scopeController = GetComponent<ScopeController>();
        _inventoryController = GetComponent<InventoryController>();
        _recoilSystem = GetComponent<RecoilSystem>();
        _cc = GetComponent<CharacterController>(); 

        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.enabled = true; 

        if (_animator != null)
        {
            _animIDIsRifleShooting = Animator.StringToHash("IsRifleShooting");
            _animIDIsPistolShooting = Animator.StringToHash("IsPistolShooting"); 
        }
    }

    private void Start()
    {
        if (_audioSource != null)
        {
            if (photonView.IsMine)
            {
                _audioSource.spatialBlend = 0f; 
                _audioSource.volume = 0.6f; 
            }
            else
            {
                _audioSource.spatialBlend = 1f; 
                _audioSource.minDistance = 5f; 
                _audioSource.maxDistance = 50f; 
                _audioSource.rolloffMode = AudioRolloffMode.Linear;
            }
        }

        if (_inventoryController != null)
        {
            _inventoryController.Init("Anubis"); 
        }

        if (photonView.IsMine)
        {
            GameObject currentAmmoObj = GameObject.Find("CurrentAmmoText");
            if (currentAmmoObj != null) currentAmmoText = currentAmmoText = currentAmmoObj.GetComponent<TMP_Text>();

            GameObject totalAmmoObj = GameObject.Find("TotalAmmoText");
            if (totalAmmoObj != null) totalAmmoText = totalAmmoObj.GetComponent<TMP_Text>();

            GameObject iconObj = GameObject.Find("WeaponIconDisplay");
            if (iconObj != null) weaponIconDisplay = iconObj.GetComponent<Image>();

            UpdateAmmoUI(GetActiveWeapon());
        }
        else
        {
            if (_scopeController != null) _scopeController.SetSpectateTarget(null);
            
            Camera[] cloneCams = GetComponentsInChildren<Camera>();
            foreach (Camera cam in cloneCams) cam.gameObject.SetActive(false);

            var vcams = GetComponentsInChildren<CinemachineCamera>(true);
            foreach (var vcam in vcams)
            {
                vcam.Priority = 0;
                var inputProvider = vcam.GetComponent<CinemachineInputAxisController>();
                if (inputProvider != null) Destroy(inputProvider);
            }
            return; 
        }

        if (_playerInput != null)
        {
            _aimAction = _playerInput.actions[aimActionName];
            if (_aimAction != null && !_aimAction.enabled) _aimAction.Enable();

            _shootAction = _playerInput.actions[shootActionName];
            if (_shootAction != null && !_shootAction.enabled) _shootAction.Enable();
        }
    }

    public WeaponController GetActiveWeapon()
    {
        if (_inventoryController != null)
        {
            var wp = _inventoryController.GetCurrentWeapon();
            if (wp != null) return wp;
        }
        
        if (!photonView.IsMine)
        {
            return GetComponentInChildren<WeaponController>(false);
        }
        return null;
    }

    private void Update()
    {
        if (photonView.IsMine)
        {
            HandleWeaponSwitching();
            HandleAimingLogic();
            HandleRotation(); 
            HandleShooting();
        }

        HandleAnimation(); 
    }

    private void LateUpdate()
    {
        if (photonView.IsMine)
        {
            bool currentAiming = _scopeController != null && _scopeController.IsAiming;
            
            if (isAiming_Synced != currentAiming)
            {
                isAiming_Synced = currentAiming;
                Hashtable hash = new Hashtable();
                hash.Add("IsAiming", isAiming_Synced);
                PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
            }
        }
        else
        {
            if (photonView.Owner != null && photonView.Owner.CustomProperties.ContainsKey("IsAiming"))
            {
                isAiming_Synced = (bool)photonView.Owner.CustomProperties["IsAiming"];
            }

            _spineRotationX = Mathf.Lerp(_spineRotationX, _targetSpineRotationX, Time.deltaTime * 15f);
        }

        if (isAiming_Synced && spineBone != null)
        {
            spineBone.Rotate(Vector3.right, _spineRotationX, Space.Self);
        }

        UpdateScopePosition();

        if (_scopeController != null && photonView.IsMine)
        {
            _scopeController.ToggleScope(isAiming_Synced);
            _scopeController.UpdateCameraPosition();
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(_spineRotationX);
            stream.SendNext(isAiming_Synced);
            stream.SendNext(isShooting_Synced); 
        }
        else
        {
            _targetSpineRotationX = (float)stream.ReceiveNext();
            isAiming_Synced = (bool)stream.ReceiveNext();
            isShooting_Synced = (bool)stream.ReceiveNext();
        }
    }

    public void SetBombInteraction(bool isInteracting)
    {
        isInteractingWithBomb = isInteracting;
        
        if (isInteracting && _scopeController != null && _scopeController.IsAiming)
        {
            _scopeController.ToggleScope(false);
            if (_sensitivityController != null) _sensitivityController.UpdateSensitivity(false);
        }

        WeaponController currentWeapon = GetActiveWeapon();
        if (currentWeapon != null && currentWeapon.gameObject != null)
        {
            currentWeapon.gameObject.SetActive(!isInteracting);
        }
    }

    private void UpdateScopePosition()
    {
        WeaponController currentWeapon = GetActiveWeapon();
        if (currentWeapon != null && _scopeController != null)
        {
            _scopeController.UpdateScopeTarget(currentWeapon.sightPosition);
        }
    }

    private void HandleWeaponSwitching()
    {
        if (_isReloading || isInteractingWithBomb) return; 
        WeaponController previousWeapon = GetActiveWeapon();

        float scroll = Mouse.current.scroll.y.ReadValue();
        if (scroll > 0) _inventoryController.EquipNext();
        else if (scroll < 0) _inventoryController.EquipPrevious();

        if (Keyboard.current.digit1Key.wasPressedThisFrame) _inventoryController.EquipByLoadoutIndex(0);
        if (Keyboard.current.digit2Key.wasPressedThisFrame) _inventoryController.EquipByLoadoutIndex(1);
        if (Keyboard.current.digit3Key.wasPressedThisFrame) _inventoryController.EquipByLoadoutIndex(2);

        WeaponController currentWeapon = GetActiveWeapon();
        if (previousWeapon != currentWeapon)
        {
            UpdateAmmoUI(currentWeapon);
            if (_scopeController != null && _scopeController.IsAiming) _scopeController.ToggleScope(false);
        }
    }

    private void HandleAnimation()
    {
        if (_animator == null) return;  

        bool isAimingInput = false;
        bool isShootingInput = false;

        if (photonView.IsMine)
        {
            isAimingInput = _aimAction != null && _aimAction.IsPressed();
            isShootingInput = _shootAction != null && _shootAction.IsPressed() && GameManager.isMatchStarted && !isInteractingWithBomb;
            isShooting_Synced = isShootingInput;

            bool isMoving = _cc != null && new Vector3(_cc.velocity.x, 0, _cc.velocity.z).magnitude > 0.1f;
            if (isAimingInput && !isMoving && !_isReloading && !isInteractingWithBomb)
            {
                _animator.speed = 0f; 
            }
            else
            {
                _animator.speed = 1f; 
            }
        }
        else
        {
            isShootingInput = isShooting_Synced;
        }

        WeaponController currentWeapon = GetActiveWeapon();
        bool isArmed = currentWeapon != null && currentWeapon.weaponName != "Hands";
        
        _animator.SetBool("IsArmed", isArmed);
        _animator.SetBool("IsInteracting", isInteractingWithBomb);

        AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(1);
        AnimatorStateInfo nextStateInfo = _animator.GetNextAnimatorStateInfo(1);
        
        bool isPunching = stateInfo.IsName("HeavyPunch") || stateInfo.IsName("LightPunch") || 
                          nextStateInfo.IsName("HeavyPunch") || nextStateInfo.IsName("LightPunch");

        float animSpeed = 10f;
        float targetWeight = (isArmed && !isInteractingWithBomb) ? 1f : 0f;

        if (isPunching) _animator.SetLayerWeight(1, 1f);
        else _animator.SetLayerWeight(1, Mathf.Lerp(_animator.GetLayerWeight(1), targetWeight, Time.deltaTime * animSpeed));

        bool isRifleShooting = false;
        bool isPistolShooting = false;

        if (isShootingInput && currentWeapon != null)
        {
            bool isLocalAiming = photonView.IsMine && isAimingInput;
            
            if (!isLocalAiming) 
            {
                if (currentWeapon.category == WeaponController.WeaponCategory.Primary) isRifleShooting = true;
                else if (currentWeapon.category == WeaponController.WeaponCategory.Pistol) isPistolShooting = true;
            }
        }

        _animator.SetBool(_animIDIsRifleShooting, isRifleShooting);
        _animator.SetBool(_animIDIsPistolShooting, isPistolShooting);
    }

    private void HandleAimingLogic()
    {
        WeaponController currentWeapon = GetActiveWeapon();
        bool isArmed = currentWeapon != null && currentWeapon.weaponName != "Hands";
        bool isAimingInput = _aimAction != null && _aimAction.IsPressed() && !_isReloading && isArmed && !isInteractingWithBomb;
        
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

        Vector2 recoilDelta = Vector2.zero;
        if (_recoilSystem != null) recoilDelta = _recoilSystem.CalculateRecoilDelta();

        if (isAiming)
        {
            if (!_wasAiming)
            {
                if (Camera.main != null)
                {
                    float camPitch = Camera.main.transform.eulerAngles.x;
                    if (camPitch > 180f) camPitch -= 360f; 
                    _spineRotationX = camPitch; 
                }
            }

            float sensitivity = _sensitivityController != null ? _sensitivityController.GetAimSensitivity() : 0.5f;
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            _spineRotationX -= (mouseDelta.y * sensitivity);
            _spineRotationX += recoilDelta.y;
            _spineRotationX = Mathf.Clamp(_spineRotationX, -lookLimitV, lookLimitV);

            HorizontalRecoilDelta = recoilDelta.x; 

            _wasAiming = true; 
        }
        else
        {
            _spineRotationX = Mathf.Lerp(_spineRotationX, 0f, Time.deltaTime * 10f);
            HorizontalRecoilDelta = 0f; 
            _wasAiming = false;
        }
    }

    private void HandleShooting()
    {
        if (!GameManager.isMatchStarted) return; 

        WeaponController currentWeapon = GetActiveWeapon();

        if (currentWeapon == null || _isReloading || isInteractingWithBomb) return;
        
        bool wantsToShoot = currentWeapon.isAutomatic ? _shootAction.IsPressed() : _shootAction.WasPressedThisFrame(); 

        if (wantsToShoot && Time.time >= _nextFireTime)
        {
            if (currentWeapon.currentAmmo > 0) 
            {
                currentWeapon.currentAmmo--;
                _nextFireTime = Time.time + currentWeapon.fireRate;
                Shoot(currentWeapon);
                UpdateAmmoUI(currentWeapon);
            }
        }

        if (!_isReloading && Keyboard.current.rKey.wasPressedThisFrame && currentWeapon.currentAmmo < currentWeapon.magSize && currentWeapon.totalAmmo > 0)
        {
            StartCoroutine(Reload(currentWeapon));
        }
    }

    IEnumerator Reload(WeaponController weapon)
    {
        if (weapon.totalAmmo <= 0) yield break;

        _isReloading = true;
        _ikWeightSmooth = 0f;

        if (_scopeController != null && _scopeController.IsAiming)
        {
            _scopeController.ToggleScope(false);
            if (_sensitivityController != null) _sensitivityController.UpdateSensitivity(false);
        }

        _animator.SetTrigger("Reload");
        photonView.RPC("PlayReloadSoundRPC", RpcTarget.All, weapon.weaponName);
        yield return new WaitForSeconds(weapon.reloadTime);

        _animator.Play("Empty", 1, 0f);
        _animator.ResetTrigger("Reload");
        yield return new WaitForEndOfFrame();

        int ammoNeeded = weapon.magSize - weapon.currentAmmo;
        int ammoToFill = Mathf.Min(weapon.totalAmmo, ammoNeeded);

        weapon.currentAmmo += ammoToFill;
        weapon.totalAmmo -= ammoToFill;

        UpdateAmmoUI(weapon);
        _isReloading = false;

        if (_aimAction != null && _aimAction.IsPressed()) _ikWeightSmooth = 1f;
    }

    public void UpdateAmmoUI(WeaponController weapon)
    {
        if (weapon == null) return; 

        if (currentAmmoText != null) currentAmmoText.text = weapon.currentAmmo.ToString();
        if (totalAmmoText != null) totalAmmoText.text = "/ " + weapon.totalAmmo.ToString();

        if (weaponIconDisplay != null && weapon.weaponIcon != null)
        {
            weaponIconDisplay.sprite = weapon.weaponIcon;
            weaponIconDisplay.preserveAspect = true;
            weaponIconDisplay.rectTransform.sizeDelta = weapon.iconUISize;
        }
    }

    private void Shoot(WeaponController weapon)
    {
        if (weapon.bulletPrefab == null || weapon.spawnBulletPosition == null) return;

        Vector3 targetPoint = GetMouseWorldPosition();
        Vector3 aimDirection = (targetPoint - weapon.spawnBulletPosition.position).normalized;

        photonView.RPC("SpawnBulletRPC", RpcTarget.All, weapon.spawnBulletPosition.position, aimDirection, weapon.bulletSpeed, weapon.weaponDamage, weapon.weaponName);

        if (_recoilSystem != null)
        {
            bool isAiming = _scopeController != null && _scopeController.IsAiming;
            _recoilSystem.GenerateRecoil(isAiming, weapon); 
        }
    }

    [PunRPC]
    public void SpawnBulletRPC(Vector3 spawnPos, Vector3 direction, float speed, float damage, string weaponName, PhotonMessageInfo info)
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
            bulletScript.Initialize(direction, speed, lag, info.Sender.ActorNumber, damage, weaponName);
        }

        WeaponController fireWeapon = _inventoryController.GetWeaponByName(weaponName);
        if (fireWeapon != null && fireWeapon.shootSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(fireWeapon.shootSound);
        }
    }

    [PunRPC]
    public void PlayReloadSoundRPC(string weaponName)
    {
        WeaponController reloadWeapon = _inventoryController.GetWeaponByName(weaponName);
        if (reloadWeapon != null && reloadWeapon.reloadSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(reloadWeapon.reloadSound);
        }

        if (!photonView.IsMine && _animator != null)
        {
            _animator.SetTrigger("Reload");
        }
    }

    private void OnAnimatorIK(int layerIndex)
    {
        WeaponController currentWeapon = GetActiveWeapon();
        if (currentWeapon == null || _animator == null) return;

        bool isAiming = photonView.IsMine ? (_scopeController != null && _scopeController.IsAiming) : isAiming_Synced;

        float targetIkWeight = (isAiming && !_isReloading && !isInteractingWithBomb) ? 1f : 0f; 
        
        _ikWeightSmooth = Mathf.Lerp(_ikWeightSmooth, targetIkWeight, Time.deltaTime * 10f);

        if (currentWeapon.gripLocation != null)
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, _ikWeightSmooth);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, _ikWeightSmooth);
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, currentWeapon.gripLocation.position);
            _animator.SetIKRotation(AvatarIKGoal.LeftHand, currentWeapon.gripLocation.rotation);
        }
        else
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
        }

        if (rightHandAimTarget != null)
        {
            if (!photonView.IsMine && spineBone != null)
            {
                Quaternion aimRot = Quaternion.Euler(_spineRotationX, transform.eulerAngles.y, 0f);
                rightHandAimTarget.position = spineBone.position + (Vector3.up * 0.2f) + (aimRot * Vector3.forward * 3f);
            }

            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, _ikWeightSmooth);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, _ikWeightSmooth);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, rightHandAimTarget.position);
            _animator.SetIKRotation(AvatarIKGoal.RightHand, rightHandAimTarget.rotation);
        }
        else
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
        }

        if (_scopeController != null && isAiming && photonView.IsMine)
        {
            _scopeController.UpdateCameraPosition();
        }
    }
}