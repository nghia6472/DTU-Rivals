using UnityEngine;
using System.Collections.Generic;

public class BulletPool : MonoBehaviour
{
    public static BulletPool Instance;

    [Header("Pool Settings")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private int poolSize = 10;

    private List<GameObject> _pooledBullets;

    private void Awake()
    {
        Instance = this;
        _pooledBullets = new List<GameObject>();

        for (int i = 0; i < poolSize; i++)
        {
            GameObject obj = Instantiate(bulletPrefab);
            obj.SetActive(false);
            _pooledBullets.Add(obj);
        }
    }

    public GameObject GetBullet()
    {
        for (int i = 0; i < _pooledBullets.Count; i++)
        {
            if (!_pooledBullets[i].activeInHierarchy)
            {
                return _pooledBullets[i];
            }
        }

        GameObject newObj = Instantiate(bulletPrefab);
        newObj.SetActive(false);
        _pooledBullets.Add(newObj);
        return newObj;
    }
}