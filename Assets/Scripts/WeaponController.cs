using UnityEngine;

public class WeaponController : MonoBehaviour
{
    [Header("Settings")]
    public string weaponName = "Rifle";
    public float fireRate = 0.1f;
    public float bulletSpeed = 600f;

    [Header("Ammo Settings")]
    public int magSize = 30;
    public int currentAmmo;
    public int totalAmmo = 90;
    public float reloadTime = 2.5f;

    [Header("UI Visuals")]
    public Sprite weaponIcon;
    public Vector2 iconUISize = new Vector2(200f, 100f);

    public enum WeaponCategory { Pistol, Rifle, Melee }
    
    [Header("Weapon Type")]
    public WeaponCategory category;

    [Header("References")]
    public GameObject bulletPrefab;
    public Transform spawnBulletPosition;
    public Transform gripLocation;
    public Transform sightPosition; 

    private void Awake()
    {
        currentAmmo = magSize; 
    }
}