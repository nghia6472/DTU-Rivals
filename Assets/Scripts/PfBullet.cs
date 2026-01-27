using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody))]
public class PfBullet : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float lifeTime  = 5f;

    private Rigidbody _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        StartCoroutine(DisableAfterTime());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    public void Initialize(Vector3 direction, float speed, float lag)
    {
        if (_rb == null) return;

        _rb.useGravity = true; 
        _rb.isKinematic = false;

        if (lag > 0)
        {
            _rb.position += direction * speed * lag;
        }

        _rb.linearVelocity = direction * speed;
    }

    private IEnumerator DisableAfterTime()
    {
        yield return new WaitForSeconds(lifeTime);
        gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger) return;

        gameObject.SetActive(false);
    }
}