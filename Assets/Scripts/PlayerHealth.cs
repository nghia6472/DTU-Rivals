using UnityEngine;
using Photon.Pun;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;

    private Image _healthBarFill; 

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
            else
            {
                Debug.LogWarning("Không tìm thấy object tên là 'HealthBarFill' trên màn hình!");
            }
        }
    }

    public void TakeDamage(float damage)
    {
        if (!photonView.IsMine) return;

        photonView.RPC("TakeDamageRPC", RpcTarget.AllBuffered, damage);
    }

    [PunRPC]
    private void TakeDamageRPC(float damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        Debug.Log($"Nhân vật {gameObject.name} của {photonView.Owner.NickName} còn {currentHealth} máu.");

        if (photonView.IsMine)
        {
            UpdateHealthUI();
        }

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
        if (photonView.IsMine)
        {
            Debug.Log("Tôi đã chết!");

            ExitGames.Client.Photon.Hashtable hash = new ExitGames.Client.Photon.Hashtable();
            hash.Add("IsDead", true);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

            PhotonNetwork.Destroy(gameObject);
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(currentHealth);
        }
        else
        {
            currentHealth = (float)stream.ReceiveNext();
        }
    }
}