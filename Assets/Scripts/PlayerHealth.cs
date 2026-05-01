using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class PlayerHealth : MonoBehaviourPunCallbacks
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Armor Settings")]
    public float maxArmor = 100f;
    public float currentArmor; 

    [Header("UI References")]
    private Image _healthBarFill;
    private Image _armorBarFill; 
    private GameObject _armorPanel;

    [Header("Death Effects")]
    [SerializeField] GameObject playerModel;

    private void Start()
    {
        currentHealth = maxHealth;
        currentArmor = 0f; 

        if (photonView.IsMine)
        {
            GameObject hpObject = GameObject.Find("HealthBarFill");
            if (hpObject != null) _healthBarFill = hpObject.GetComponent<Image>();

            GameObject armorFillObject = GameObject.Find("ArmorBarFill");
            if (armorFillObject != null) _armorBarFill = armorFillObject.GetComponent<Image>();
            _armorPanel = GameObject.Find("ArmorPanel");

            UpdateUI();
        }
    }

    public void BuyArmor(float armorAmount)
    {
        if (photonView.IsMine)
        {
            photonView.RPC("RPC_AddArmor", RpcTarget.All, armorAmount);
        }
    }

    [PunRPC]
    private void RPC_AddArmor(float armorAmount)
    {
        currentArmor += armorAmount;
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

    public void TakeDamage(float damage, int shooterID, string weaponName)
    {
        photonView.RPC("RPC_MasterCalculateDamage", RpcTarget.MasterClient, damage, shooterID, weaponName);
    }

    [PunRPC]
    private void RPC_MasterCalculateDamage(float damage, int shooterID, string weaponName)
    {
        if (!PhotonNetwork.IsMasterClient || currentHealth <= 0) return;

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

        if (currentHealth <= 0)
        {
            RewardKiller(shooterID, 300);

            if (KillFeedManager.Instance != null)
            {
                KillFeedManager.Instance.BroadcastKill(shooterID, photonView.Owner.ActorNumber, weaponName);
            }
        }

        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        photonView.RPC("RPC_SyncHealthAndArmor", RpcTarget.All, currentHealth, currentArmor);
    }

    private void RewardKiller(int killerID, int rewardAmount)
    {
        Player killer = PhotonNetwork.CurrentRoom.GetPlayer(killerID);
        
        if (killer != null && killer.CustomProperties.ContainsKey("Cash"))
        {
            int currentCash = (int)killer.CustomProperties["Cash"];
            currentCash += rewardAmount;
            
            if (currentCash > 9000) currentCash = 9000;

            ExitGames.Client.Photon.Hashtable hash = new ExitGames.Client.Photon.Hashtable();
            hash.Add("Cash", currentCash);
            killer.SetCustomProperties(hash);
            
            Debug.Log($"Đã cộng ${rewardAmount} cho người chơi {killer.NickName}");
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
        if (_healthBarFill != null)
        {
            _healthBarFill.fillAmount = currentHealth / maxHealth;
        }

        if (_armorBarFill != null)
        {
            _armorBarFill.fillAmount = currentArmor / maxArmor;
        }

        if (_armorPanel != null)
        {
            _armorPanel.SetActive(currentArmor > 0);
        }
    }

    private void Die()
    {
        if (playerModel != null) playerModel.SetActive(false);

        MonoBehaviour[] scripts = GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour script in scripts)
        {
            if (script != this && script is not PhotonView && script is not PhotonTransformView)
            {
                script.enabled = false;
            }
        }
        
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (GetComponent<Rigidbody>()) GetComponent<Rigidbody>().isKinematic = true;

        if (photonView.IsMine)
        {
            Hashtable hash = new Hashtable();
            hash.Add("IsDead", true);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
        }
    }
}