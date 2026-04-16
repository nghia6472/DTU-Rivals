using UnityEngine;
using UnityEngine.UI;
using System.IO;
using Photon.Pun;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class AvatarManager : MonoBehaviour
{
    [Header("UI References")]
    public Image currentAvatarDisplay; 
    
    [Header("Scroll View")]
    public AvatarSelectorUI scrollviewSelector;

    private string customAvatarPath;

    private void Start()
    {
        customAvatarPath = Application.persistentDataPath + "/customAvatar.png";
        LoadSavedAvatar();
    }

    public void OpenAvatarSelection()
    {
        if (scrollviewSelector != null) 
        {
            scrollviewSelector.OpenPanel();
        }
        else
        {
            Debug.LogError("Chưa kéo thả AvatarSelectorUI vào AvatarManager!");
        }
    }

    public void OnAvatarSelectedFromScrollView(int index)
    {
        if (index >= 0 && index < AvatarDatabase.Instance.avatars.Length)
        {
            currentAvatarDisplay.sprite = AvatarDatabase.Instance.avatars[index];
            SaveAvatarIndex(index);
        }
    }

    public void ImportAvatarFromPC()
    {
        #if UNITY_EDITOR
        string path = UnityEditor.EditorUtility.OpenFilePanel("Chọn ảnh Avatar", "", "png,jpg,jpeg");
        if (!string.IsNullOrEmpty(path))
        {
            LoadImageFromPath(path, true);
        }
        #else
        Debug.LogWarning("Chức năng tải ảnh từ máy tính chỉ hoạt động trong Editor hoặc cần Plugin ngoài.");
        #endif
    }

    private void LoadImageFromPath(string path, bool isNewImport)
    {
        if (File.Exists(path))
        {
            byte[] imageBytes = File.ReadAllBytes(path);
            Texture2D texture = new Texture2D(2, 2);
            
            if (texture.LoadImage(imageBytes)) 
            {
                Sprite customSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                currentAvatarDisplay.sprite = customSprite;
                
                if (scrollviewSelector != null && scrollviewSelector.avatarSelectPanel != null)
                    scrollviewSelector.avatarSelectPanel.SetActive(false);

                if (isNewImport)
                {
                    File.WriteAllBytes(customAvatarPath, imageBytes);
                    SaveAvatarIndex(-1);
                }
            }
        }
    }

    private void SaveAvatarIndex(int index)
    {
        PlayerPrefs.SetInt("PlayerAvatarIndex", index);
        PlayerPrefs.Save();

        Hashtable hash = new Hashtable();
        hash.Add("AvatarID", index);
        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
    }

    private void LoadSavedAvatar()
    {
        int savedIndex = PlayerPrefs.GetInt("PlayerAvatarIndex", 0);
        
        if (savedIndex >= 0 && savedIndex < AvatarDatabase.Instance.avatars.Length)
        {
            currentAvatarDisplay.sprite = AvatarDatabase.Instance.avatars[savedIndex];

            Hashtable hash = new Hashtable();
            hash.Add("AvatarID", savedIndex);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
        }
        else if (savedIndex == -1)
        {
            LoadImageFromPath(customAvatarPath, false);

            Hashtable hash = new Hashtable();
            hash.Add("AvatarID", -1);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
        }
    }
}