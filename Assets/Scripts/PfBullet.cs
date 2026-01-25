using UnityEngine;
using System.Collections;
using Photon.Pun;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BulletImpactHandler))]
public class PfBullet : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float lifeTime  = 5f;
    [SerializeField] private LayerMask collisionLayers = ~0;

    private Rigidbody _rb;
    private BulletImpactHandler _impactHandler;
    private Vector3 _lastPosition;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _impactHandler = GetComponent<BulletImpactHandler>();
    }

    private void OnEnable()
    {
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        _lastPosition = transform.position;
        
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
        
        _lastPosition = transform.position;

        _rb.linearVelocity = direction * speed;
    }

    private void FixedUpdate()
    {
        CheckCollisionByRaycast();
    
        _lastPosition = transform.position;
    }

    private void CheckCollisionByRaycast()
    {
        Vector3 direction = transform.position - _lastPosition;
        float distance = direction.magnitude;

        if (distance <= 0) return;

        if (Physics.Raycast(_lastPosition, direction.normalized, out RaycastHit hit, distance, collisionLayers, QueryTriggerInteraction.Ignore))
        {
            transform.position = hit.point;

            Vector3 spawnPoint = hit.point + (hit.normal * 0.05f);

            HandleImpact(hit.collider, spawnPoint, Quaternion.LookRotation(hit.normal));
        }
    }

    private void HandleImpact(Collider other, Vector3 hitPos, Quaternion hitRot)
    {
        if (_impactHandler == null) _impactHandler = GetComponent<BulletImpactHandler>();

        if (_impactHandler != null)
        {
            _impactHandler.ProcessImpact(other, hitPos, hitRot);
        }

        gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger) return;

        if (((1 << other.gameObject.layer) & collisionLayers) == 0) return;

        HandleImpact(other, transform.position, Quaternion.LookRotation(-transform.forward));
    }

    private IEnumerator DisableAfterTime()
    {
        yield return new WaitForSeconds(lifeTime);
        gameObject.SetActive(false);
    }
}