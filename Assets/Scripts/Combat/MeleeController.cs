using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun;
using System.Collections;

[RequireComponent(typeof(PhotonView))]
public class MeleeController : MonoBehaviourPun
{
    [Header("Đánh Thường")]
    public float lightDamage = 25f;
    public float lightCooldown = 0.8f; 
    public float lightDelay = 0.3f;    

    [Header("Đánh Mạnh")]
    public float heavyDamage = 75f;
    public float heavyCooldown = 1.5f;
    public float heavyDelay = 0.5f;

    [Header("Shared Settings")]
    public float meleeRange = 1.2f;
    public float meleeRadius = 0.5f;
    public Transform attackPoint;
    public LayerMask hitLayers;

    private Animator _animator;
    private InventoryController _inventory;
    private PlayerInput _playerInput;
    private ThirdPersonShooterController _shooterController;
    
    private InputAction _lightAttackAction;
    private InputAction _heavyAttackAction;

    private float _nextAttackTime = 0f;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _inventory = GetComponent<InventoryController>();
        _playerInput = GetComponent<PlayerInput>();
        _shooterController = GetComponent<ThirdPersonShooterController>();
    }

    private void Start()
    {
        if (_playerInput != null)
        {
            _lightAttackAction = _playerInput.actions["Shoot"]; 
            _heavyAttackAction = _playerInput.actions["Aim"]; 
        }

        if (attackPoint == null) attackPoint = this.transform;
    }

    private void Update()
    {
        if (!photonView.IsMine || !GameManager.isMatchStarted) return;

        if (_shooterController != null && _shooterController.isInteractingWithBomb) return;

        WeaponController currentWeapon = _inventory.GetCurrentWeapon();
        if (currentWeapon != null && currentWeapon.weaponName == "Hands")
        {
            if (Time.time >= _nextAttackTime)
            {
                if (_lightAttackAction != null && _lightAttackAction.IsPressed())
                {
                    PerformMeleeAttack(false);
                }
                else if (_heavyAttackAction != null && _heavyAttackAction.WasPressedThisFrame())
                {
                    PerformMeleeAttack(true);
                }
            }
        }
    }

    private void PerformMeleeAttack(bool isHeavy)
    {
        float currentCooldown = isHeavy ? heavyCooldown : lightCooldown;
        float currentDelay = isHeavy ? heavyDelay : lightDelay;
        float currentDamage = isHeavy ? heavyDamage : lightDamage;
        
        _nextAttackTime = Time.time + currentCooldown;

        photonView.RPC("RPC_PlayMeleeAnimation", RpcTarget.All, isHeavy);

        StartCoroutine(DealDamageRoutine(currentDelay, currentDamage));
    }

    [PunRPC]
    private void RPC_PlayMeleeAnimation(bool isHeavy)
    {
        string animTrigger = isHeavy ? "HeavyPunch" : "LightPunch";
        if (_animator != null)
        {
            _animator.SetTrigger(animTrigger);
        }
    }

    private IEnumerator DealDamageRoutine(float delay, float damageAmount)
    {
        yield return new WaitForSeconds(delay);

        Vector3 hitCenter = attackPoint.position + attackPoint.forward * (meleeRange / 2f);
        Collider[] hitColliders = Physics.OverlapSphere(hitCenter, meleeRadius, hitLayers, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hitColliders)
        {
            if (hit.transform.root == this.transform.root) continue;

            Hitbox hitbox = hit.GetComponent<Hitbox>();
            if (hitbox != null)
            {
                int myActorNumber = PhotonNetwork.LocalPlayer.ActorNumber;
                
                hitbox.OnHit(damageAmount, myActorNumber, "Hands");
                break; 
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.color = new Color(1, 0, 0, 0.5f);
            Vector3 hitCenter = attackPoint.position + attackPoint.forward * (meleeRange / 2f);
            Gizmos.DrawWireSphere(hitCenter, meleeRadius);
        }
    }
}