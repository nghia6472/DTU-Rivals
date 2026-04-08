using UnityEngine;
using UnityEngine.UI;
using System.IO;
using Photon.Pun;
using ExitGames.Client.Photon;

public class AvatarManager : MonoBehaviour
{
    [Header("UI References")]
    public Image currentAvatarDisplay; 
    
    [Header("Scroll View")]
    public AvatarSelectorUI scrollviewSelector;

    private void Start()
    {
        LoadSavedAvatar();
    }

    /// <summary>
    /// </summary>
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

    /// <summary>
    /// </summary>
    public void OnAvatarSelectedFromScrollView(int index)
    {
        if (index >= 0 && index < AvatarDatabase.Instance.avatars.Length)
        {
            currentAvatarDisplay.sprite = AvatarDatabase.Instance.avatars[index];
            
            SaveAvatarIndex(index);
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
    }
}