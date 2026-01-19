using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SimpleFPS
{
    public class User : MonoBehaviour
    {
        public TextMeshProUGUI nameText;
        public Image avatarImage;


        void Start()
        {
            ProfileDataManager.LoadProfile();        
            int index = ProfileDataManager.AvatarIndex;

            if (index >= 0 && index < AvatarDatabase.Instance.avatars.Length)
            {
                avatarImage.sprite = AvatarDatabase.Instance.avatars[index];
            }
            nameText.text = ProfileDataManager.PlayerName;
        }
    }
}
