using UnityEngine;

public class Hitbox : MonoBehaviour
{
    [SerializeField] private PlayerHealth _healthScript;

    [SerializeField] private float _damageMultiplier = 1f;

    public void OnHit(float rawDamage)
    {
        float finalDamage = rawDamage * _damageMultiplier;
        Debug.Log($"Hitbox {gameObject.name} bị trúng! Nhận {finalDamage} sát thương.");

        _healthScript.TakeDamage(finalDamage);
    }
}