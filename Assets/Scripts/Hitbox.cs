using UnityEngine;

public class Hitbox : MonoBehaviour
{
    [SerializeField] private PlayerHealth _healthScript;

    [SerializeField] private float _damageMultiplier = 1f;

    public void OnHit(float rawDamage, int shooterID) 
    {
        float finalDamage = rawDamage * _damageMultiplier;
        _healthScript.TakeDamage(finalDamage, shooterID); 
    }
}