using UnityEngine;

public class WeaponController : MonoBehaviour
{
    [Header("Settings")]
    public string weaponName = "Primary";
    public bool isAutomatic = true;
    public float fireRate = 0.1f;
    public float bulletSpeed = 600f;
    public float weaponDamage = 30f;

    [Header("Audio")]
    public AudioClip shootSound;
    public AudioClip reloadSound;

    [Header("Recoil Settings")]
    public Vector2 hipfireVerticalRecoil = new Vector2(1f, 2.5f);
    public Vector2 hipfireHorizontalRecoil = new Vector2(-1.5f, 1.5f);
    
    public Vector2 adsVerticalRecoil = new Vector2(0.5f, 1.2f);
    public Vector2 adsHorizontalRecoil = new Vector2(-0.5f, 0.5f);
    
    public float snappiness = 20f;
    public float returnSpeed = 2f;
    public float resetCooldown = 0.3f;

    [Header("Ammo Settings")]
    public int magSize = 30;
    public int currentAmmo;
    public int totalAmmo = 90;
    public float reloadTime = 2.5f;

    [Header("UI Visuals")]
    public Sprite weaponIcon;
    public Vector2 iconUISize = new Vector2(200f, 100f);

    public enum WeaponCategory { Pistol, Primary, Melee } 
    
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