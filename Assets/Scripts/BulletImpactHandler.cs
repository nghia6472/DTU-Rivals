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
        string tag = other.transform.tag;

        switch (tag)
        {
            case "Blood":
            case "Player":
                SpawnEffect(bloodImpactPrefabs, hitPosition, hitRotation);
                break;
            
            case "Metal":
                SpawnEffect(metalImpactPrefabs, hitPosition, hitRotation);
                break;

            case "Dirt":
            case "Ground":
            case "Terrain":
                SpawnEffect(dirtImpactPrefabs, hitPosition, hitRotation);
                break;

            case "Concrete":
            case "Wall":
                SpawnEffect(concreteImpactPrefabs, hitPosition, hitRotation);
                break;
            
            default:
                SpawnEffect(dirtImpactPrefabs, hitPosition, hitRotation);
                break;
        }
    }

    private void SpawnEffect(Transform[] prefabs, Vector3 position, Quaternion rotation)
    {
        if (prefabs == null || prefabs.Length == 0)
        {
            return;
        }

        Transform selectedPrefab = prefabs[Random.Range(0, prefabs.Length)];
        
        if (selectedPrefab == null)
        {
             return;
        }

        Instantiate(selectedPrefab, position, rotation);
    }
}