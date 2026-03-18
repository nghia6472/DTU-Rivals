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

    [Header("Ballistics")]
    [Tooltip("Thời gian bay thẳng trước khi bắt đầu chịu trọng lực")]
    [SerializeField] private float flatDistance = 60f;

    [Header("Damage")]
    public float baseDamage = 20f;

    [Tooltip("Đồ thị độ mạnh của trọng lực theo thời gian")]
    [SerializeField] private AnimationCurve gravityCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(1f, 0.35f),
        new Keyframe(3f, 1f)
    );

    [Tooltip("Độ lớn tổng thể của trọng lực")]
    [SerializeField] private float gravityScale = 9.81f;

    private Rigidbody _rb;
    private BulletImpactHandler _impactHandler;
    private Vector3 _lastPosition;
    private Vector3 _startPosition;
    private float _timeSpawned;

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
        _startPosition = transform.position;
        _timeSpawned = Time.time;
        
        StartCoroutine(DisableAfterTime());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    public void Initialize(Vector3 direction, float speed, float lag)
    {
        if (_rb == null) return;

        _rb.useGravity = false; 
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
        ApplyBallistics();
        CheckCollisionByRaycast();
    
        _lastPosition = transform.position;
    }

    private void ApplyBallistics()
    {
        float distanceTraveled = Vector3.Distance(_startPosition, transform.position);

        if (distanceTraveled < flatDistance) return;

        float timeAlive = Time.time - _timeSpawned;
        float gravityStrength = gravityCurve.Evaluate(timeAlive);
        Vector3 gravityForce = Vector3.down * gravityScale * gravityStrength;
        
        _rb.AddForce(gravityForce, ForceMode.Acceleration);
    }

    private void CheckCollisionByRaycast()
    {
        Vector3 direction = transform.position - _lastPosition;
        float distance = direction.magnitude;

        if (distance <= 0) return;

        if (Physics.Raycast(_lastPosition, direction.normalized, out RaycastHit hit, distance, collisionLayers, QueryTriggerInteraction.Ignore))
        {
            transform.position = hit.point;
            Vector3 spawnPoint = hit.point + (hit.normal * 0.01f);

            HandleImpact(hit.collider, spawnPoint, Quaternion.LookRotation(hit.normal));
        }
    }


    private void HandleImpact(Collider other, Vector3 hitPos, Quaternion hitRot)
    {
        Debug.Log("Viên đạn vừa đập vào: " + other.gameObject.name + " | Có Layer là: " + LayerMask.LayerToName(other.gameObject.layer));

        Hitbox hitPart = other.GetComponent<Hitbox>();
        if (hitPart != null)
        {
            Debug.Log("Đã tìm thấy Hitbox! Đang truyền sát thương...");
            hitPart.OnHit(baseDamage);
        }
        else 
        {
            Debug.LogWarning("Vật thể này KHÔNG CÓ script Hitbox!");
        }

        if (_impactHandler == null) _impactHandler = GetComponent<BulletImpactHandler>();
        if (_impactHandler != null)
        {
            _impactHandler.ProcessImpact(other, hitPos, hitRot);
        }

        gameObject.SetActive(false);
    }

    private void OnCollisionEnter(Collision collision)
    {
        Vector3 hitPoint = collision.contacts[0].point;
        Quaternion hitRotation = Quaternion.LookRotation(collision.contacts[0].normal);
        HandleImpact(collision.collider, hitPoint, hitRotation);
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