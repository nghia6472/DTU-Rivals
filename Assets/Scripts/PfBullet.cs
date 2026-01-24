using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PfBullet : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float destroyAfter = 3f;

    private Rigidbody _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    public void Initialize(Vector3 direction, float speed, float lag)
    {
        if (_rb == null) return;
        if (lag > 0)
        {
             _rb.position += direction * speed * lag;
        }

        _rb.isKinematic = false;
        _rb.linearVelocity = direction * speed; 

        Destroy(gameObject, destroyAfter);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger) return;
        Destroy(gameObject);
    }
}