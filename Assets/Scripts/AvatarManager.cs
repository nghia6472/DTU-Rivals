using UnityEngine;
using UnityEngine.UI;
using System.IO;
using Photon.Pun;
using ExitGames.Client.Photon;

public class AvatarManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Nơi hiển thị Avatar đang chọn ở màn hình Lobby")]
    public Image currentAvatarDisplay; 
    
    [Tooltip("Panel chứa danh sách các Avatar để chọn")]
    public GameObject avatarSelectionPanel; 

    [Header("Kho Avatar Có Sẵn")]
    [Tooltip("Kéo thả các ảnh Avatar mặc định của game vào mảng này")]
    public Sprite[] defaultAvatars; 

    private void Start()
    {
        LoadSavedAvatar();
    }

    /// <summary>
    /// </summary>
    public void OpenAvatarSelection()
    {
        if (avatarSelectionPanel != null) 
            avatarSelectionPanel.SetActive(true);
    }

    /// <summary>
    /// </summary>
    public void CloseAvatarSelection()
    {
        if (avatarSelectionPanel != null) 
            avatarSelectionPanel.SetActive(false);
    }

    /// <summary>
    /// </summary>
    public void SelectDefaultAvatar(int index)
    {
        if (index >= 0 && index < defaultAvatars.Length)
        {
            currentAvatarDisplay.sprite = defaultAvatars[index];
            SaveAvatarIndex(index);
            
            avatarSelectionPanel.SetActive(false);
        }
    }

    /// <summary>
    /// </summary>
    public void ImportAvatarFromPC()
    {
        #if UNITY_EDITOR
        string path = UnityEditor.EditorUtility.OpenFilePanel("Chọn ảnh Avatar", "", "png,jpg,jpeg");
        if (!string.IsNullOrEmpty(path))
        {
            LoadImageFromPath(path);
            avatarSelectionPanel.SetActive(false);
        }
        
        Debug.LogWarning("Chức năng mở cửa sổ chọn file khi Build cần dùng Plugin ngoài.");
        #endif
    }

    private void LoadImageFromPath(string path)
    {
        if (File.Exists(path))
        {
            byte[] imageBytes = File.ReadAllBytes(path);
            
            Texture2D texture = new Texture2D(2, 2);
            
            if (texture.LoadImage(imageBytes)) 
            {
                Sprite customSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                currentAvatarDisplay.sprite = customSprite;
                SaveAvatarIndex(-1); 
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
        
        if (savedIndex >= 0 && savedIndex < defaultAvatars.Length)
        {
            currentAvatarDisplay.sprite = defaultAvatars[savedIndex];

            Hashtable hash = new Hashtable();
            hash.Add("AvatarID", savedIndex);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
        }
    }
}