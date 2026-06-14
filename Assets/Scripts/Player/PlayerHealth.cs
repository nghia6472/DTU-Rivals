using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using Unity.Cinemachine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class PlayerHealth : MonoBehaviourPunCallbacks
{
    public static PlayerHealth LocalPlayerInstance;
    public int currentArmorPrice = 0;
    
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Armor Settings")]
    public float maxArmor = 100f;
    public float currentArmor; 

    [Header("UI References")]
    private GameObject _armorPanel;
    private GameManager _gameManager;

    [Header("Death Effects")]
    [SerializeField] GameObject playerModel;

    private bool _isDeadLocal = false;

    private void Start()
    {
        currentHealth = maxHealth;
        currentArmor = 0f; 
        _isDeadLocal = false;

        _gameManager = FindFirstObjectByType<GameManager>();

        if (_gameManager != null && _gameManager.currentRound > 1)
        {
            if (photonView.Owner != null && photonView.Owner.CustomProperties.ContainsKey("SavedArmor"))
            {
                currentArmor = (int)photonView.Owner.CustomProperties["SavedArmor"];
            }
        }

        if (photonView.IsMine)
        {
            LocalPlayerInstance = this;
            _armorPanel = GameObject.Find("Armor Panel"); 

            UpdateUI();
        }
    }

    public void SetArmor(float armorAmount, int price)
    {
        if (photonView.IsMine)
        {
            currentArmorPrice = price;
            photonView.RPC("RPC_SetArmor", RpcTarget.All, armorAmount);
        }
    }

    [PunRPC]
    private void RPC_SetArmor(float armorAmount)
    {
        currentArmor = armorAmount;
        if (currentArmor > maxArmor) currentArmor = maxArmor;
        
        if (photonView.IsMine) UpdateUI();
    }

    public void RemoveArmor(int amount)
    {
        if (photonView.IsMine)
        {
            photonView.RPC("RPC_RemoveArmor", RpcTarget.All, (float)amount);
        }
    }

    [PunRPC]
    private void RPC_RemoveArmor(float amount)
    {
        currentArmor -= amount;
        if (currentArmor < 0) currentArmor = 0;
        
        if (photonView.IsMine) UpdateUI();
    }

    public void RefundArmor()
    {
        if (photonView.IsMine)
        {
            float startingArmor = 0f;
            
            if (_gameManager != null)
            {
                startingArmor = _gameManager.roundStartArmor;
            }
            
            photonView.RPC("RPC_SetArmor", RpcTarget.All, startingArmor);
        }
    }

    public void TakeDamage(float damage, int shooterID, string weaponName)
    {
        photonView.RPC("RPC_MasterCalculateDamage", RpcTarget.MasterClient, damage, shooterID, weaponName);
    }

    [PunRPC]
    private void RPC_MasterCalculateDamage(float damage, int shooterID, string weaponName)
    {
        if (!PhotonNetwork.IsMasterClient || currentHealth <= 0) return;

        float startingHealth = currentHealth;
        float startingArmor = currentArmor;

        if (currentArmor > 0)
        {
            float damageToArmor = damage * 0.6f; 
            float damageToHealth = damage - damageToArmor; 

            currentArmor -= damageToArmor;

            if (currentArmor <= 0)
            {
                damageToHealth += Mathf.Abs(currentArmor);
                currentArmor = 0;
            }

            currentHealth -= damageToHealth;
        }
        else
        {
            currentHealth -= damage;
        }

        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        float actualDamageDealt = (startingHealth - currentHealth) + (startingArmor - currentArmor);
        
        Player shooter = PhotonNetwork.CurrentRoom.GetPlayer(shooterID);
        Player victim = photonView.Owner;

        if (shooter != null)
        {
            float currentShooterDamage = shooter.CustomProperties.ContainsKey("Damage") ? System.Convert.ToSingle(shooter.CustomProperties["Damage"]) : 0f;
            currentShooterDamage += actualDamageDealt;

            Hashtable shooterHash = new Hashtable();
            shooterHash.Add("Damage", currentShooterDamage);

            if (currentHealth <= 0)
            {
                int kills = shooter.CustomProperties.ContainsKey("Kills") ? (int)shooter.CustomProperties["Kills"] : 0;
                shooterHash.Add("Kills", kills + 1);
            }

            shooter.SetCustomProperties(shooterHash);
        }

        if (currentHealth <= 0)
        {
            RewardKiller(shooterID, 300);

            int deaths = victim.CustomProperties.ContainsKey("Deaths") ? (int)victim.CustomProperties["Deaths"] : 0;
            Hashtable victimHash = new Hashtable();
            victimHash.Add("Deaths", deaths + 1);
            victim.SetCustomProperties(victimHash);

            if (KillFeedManager.Instance != null)
            {
                KillFeedManager.Instance.BroadcastKill(shooterID, victim.ActorNumber, weaponName);
            }
        }

        photonView.RPC("RPC_SyncHealthAndArmor", RpcTarget.All, currentHealth, currentArmor);
    }

    private void RewardKiller(int killerID, int rewardAmount)
    {
        Player shooter = PhotonNetwork.CurrentRoom.GetPlayer(killerID);
        
        if (shooter != null && shooter.CustomProperties.ContainsKey("Cash"))
        {
            int currentCash = (int)shooter.CustomProperties["Cash"];
            currentCash += rewardAmount;
            
            if (currentCash > 9000) currentCash = 9000;

            Hashtable hash = new Hashtable();
            hash.Add("Cash", currentCash);
            shooter.SetCustomProperties(hash);
        }
    }

    [PunRPC]
    private void RPC_SyncHealthAndArmor(float newHealth, float newArmor)
    {
        currentHealth = newHealth;
        currentArmor = newArmor;
        
        if (photonView.IsMine) UpdateUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void UpdateUI()
    {
        if (_gameManager != null)
        {
            _gameManager.UpdateHealthUI(Mathf.CeilToInt(currentHealth));
            _gameManager.UpdateArmorUI(Mathf.CeilToInt(currentArmor));
        }

        if (_armorPanel != null)
        {
            _armorPanel.SetActive(currentArmor > 0);
        }
    }

    private void Die()
    {
        if (_isDeadLocal) return;
        _isDeadLocal = true;

        Animator anim = GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetBool("isGrounded", false);
            anim.SetBool("isIdling", false);
            anim.SetBool("isJumping", false);
            anim.SetBool("isFalling", false);
            anim.SetBool("IsDead", true);
            anim.SetTrigger("Die");
            anim.SetLayerWeight(1, 0f); 
        }

        MonoBehaviour[] scripts = GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour script in scripts)
        {
            if (script != this && script is not PhotonView && script is not PhotonTransformView)
            {
                script.enabled = false;
            }
        }
        
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        if (photonView.IsMine)
        {
            Hashtable hash = new Hashtable();
            hash.Add("IsDead", true);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

            CinemachineCamera myCam = GetComponentInChildren<CinemachineCamera>(true);

            foreach (Transform child in transform)
            {
                if (child.GetComponentInChildren<CinemachineCamera>(true) == null && child.GetComponentInChildren<Camera>(true) == null)
                {
                    child.gameObject.SetActive(false);
                }
            }

            if (SpectatorManager.Instance != null && myCam != null)
            {
                SpectatorManager.Instance.StartSpectating(myCam);
            }
        }
    }
}