using UnityEngine;

public class WeaponController : MonoBehaviour
{
    [Header("Settings")]
    public string weaponName = "Rifle";
    public float fireRate = 0.1f;
    public float bulletSpeed = 600f;

    [Header("References")]
    public GameObject bulletPrefab;
    public Transform spawnBulletPosition;
    public Transform gripLocation;

    [Tooltip("Vị trí mắt camera khi ngắm")]
    public Transform sightPosition; 
}