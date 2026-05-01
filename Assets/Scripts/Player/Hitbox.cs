using UnityEngine;

public class Hitbox : MonoBehaviour
{
    [SerializeField] private PlayerHealth _healthScript;

    [SerializeField] private float _damageMultiplier = 1f;

    public void OnHit(float rawDamage, int shooterID, string weaponName) 
    {
        float finalDamage = rawDamage * _damageMultiplier;
        
        if (_healthScript != null)
        {
            _healthScript.TakeDamage(finalDamage, shooterID, weaponName); 
        }
        else
        {
            Debug.LogWarning("Hitbox này chưa được gắn PlayerHealth Script!");
        }
    }
}