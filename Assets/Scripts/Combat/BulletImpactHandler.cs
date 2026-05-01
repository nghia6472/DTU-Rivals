using UnityEngine;

public class BulletImpactHandler : MonoBehaviour
{
    [Header("Impact Effect Prefabs")]
    public Transform[] bloodImpactPrefabs;
    public Transform[] metalImpactPrefabs;
    public Transform[] dirtImpactPrefabs;
    public Transform[] concreteImpactPrefabs;

    public void ProcessImpact(Collider other, Vector3 hitPosition, Quaternion hitRotation)
    {
        if (other.GetComponentInParent<PlayerHealth>() != null)
        {
            SpawnEffect(bloodImpactPrefabs, hitPosition, hitRotation, other.transform);
            return;
        }

        string tag = other.transform.tag;

        switch (tag)
        {
            case "Metal":
                SpawnEffect(metalImpactPrefabs, hitPosition, hitRotation, other.transform);
                break;

            case "Concrete":
            case "Wall":
                SpawnEffect(concreteImpactPrefabs, hitPosition, hitRotation, other.transform);
                break;

            case "Dirt":
            case "Ground":
            case "Terrain":
            default:
                SpawnEffect(dirtImpactPrefabs, hitPosition, hitRotation, other.transform);
                break;
        }
    }

    private void SpawnEffect(Transform[] prefabs, Vector3 position, Quaternion rotation, Transform parent)
    {
        if (prefabs == null || prefabs.Length == 0) return;

        Transform selectedPrefab = prefabs[Random.Range(0, prefabs.Length)];
        if (selectedPrefab == null) return;

        var instance = Instantiate(selectedPrefab, position, rotation);

        instance.SetParent(parent);
        instance.Rotate(Vector3.forward, Random.Range(0, 360));
    }
}