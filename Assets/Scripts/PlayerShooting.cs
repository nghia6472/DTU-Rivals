using UnityEngine;
using Photon.Pun;

public class PlayerShooting : MonoBehaviourPun
{
    [Header("References")]
    [Tooltip("Kéo súng (WeaponController) đang cầm vào đây")]
    public WeaponController currentWeapon;
    
    [Tooltip("Kéo Camera của nhân vật vào đây")]
    public Camera playerCamera;

    private float _nextFireTime;

    private void Update()
    {
        if (!photonView.IsMine) return;

        if (Input.GetButton("Fire1") && Time.time >= _nextFireTime && currentWeapon != null)
        {
            if (currentWeapon.currentAmmo > 0)
            {
                _nextFireTime = Time.time + currentWeapon.fireRate;
                Shoot();
            }
            else
            {
                Debug.Log("Hết đạn! Hãy gọi hàm Reload ở đây.");
            }
        }
    }

    private void Shoot()
    {
        currentWeapon.currentAmmo--;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 targetPoint;

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            targetPoint = hit.point;
        }
        else
        {
            targetPoint = ray.GetPoint(1000f);
        }

        Vector3 shootDirection = (targetPoint - currentWeapon.spawnBulletPosition.position).normalized;

        photonView.RPC("RPC_FireBullet", RpcTarget.All, currentWeapon.spawnBulletPosition.position, shootDirection, currentWeapon.bulletSpeed);
    }

    [PunRPC]
    private void RPC_FireBullet(Vector3 spawnPos, Vector3 direction, float speed, PhotonMessageInfo info)
    {
        if (currentWeapon != null && currentWeapon.bulletPrefab != null)
        {
            GameObject bulletObj = Instantiate(currentWeapon.bulletPrefab, spawnPos, Quaternion.LookRotation(direction));
            
            PfBullet bulletScript = bulletObj.GetComponent<PfBullet>();
            if (bulletScript != null)
            {
                float lag = (float)(PhotonNetwork.Time - info.SentServerTime);
                bulletScript.Initialize(direction, speed, Mathf.Max(0f, lag)); 
            }
        }
    }
}