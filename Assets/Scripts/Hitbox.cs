using UnityEngine;

public class Hitbox : MonoBehaviour
{
    [SerializeField] private PlayerHealth _healthScript;

    [SerializeField] private float _damageMultiplier = 1f;

    public void OnHit(float rawDamage)
    {
        float finalDamage = rawDamage * _damageMultiplier;
        _healthScript.TakeDamage(finalDamage);
    }
}