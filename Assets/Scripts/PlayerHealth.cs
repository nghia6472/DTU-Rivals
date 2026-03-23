using UnityEngine;
using Photon.Pun;
using UnityEngine.UI;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class PlayerHealth : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("UI (Filled Image)")]
    private Image _healthBarFill;

    [Header("Death Effects")]
    [Tooltip("Drag Player Object")]
    [SerializeField] GameObject playerModel;

    private void Start()
    {
        currentHealth = maxHealth;

        if (photonView.IsMine)
        {
            GameObject uiObject = GameObject.Find("HealthBarFill");
            if (uiObject != null)
            {
                _healthBarFill = uiObject.GetComponent<Image>();
                UpdateHealthUI();
            }
        }
    }

    public void TakeDamage(float damage)
    {
        photonView.RPC("RPC_MasterCalculateDamage", RpcTarget.MasterClient, damage);
    }

    [PunRPC]
    private void RPC_MasterCalculateDamage(float damage)
    {
        if (!PhotonNetwork.IsMasterClient || currentHealth <= 0) return;

        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        photonView.RPC("RPC_SyncHealth", RpcTarget.All, currentHealth);
    }

    [PunRPC]
    private void RPC_SyncHealth(float newHealth)
    {
        currentHealth = newHealth;
        
        if (photonView.IsMine) UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void UpdateHealthUI()
    {
        if (_healthBarFill != null)
        {
            _healthBarFill.fillAmount = currentHealth / maxHealth;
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

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting) stream.SendNext(currentHealth);
        else currentHealth = (float)stream.ReceiveNext();
    }
}