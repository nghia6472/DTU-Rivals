using UnityEngine;

public class AvatarDatabase : MonoBehaviour
{
    public static AvatarDatabase Instance;
    public Sprite[] avatars;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
