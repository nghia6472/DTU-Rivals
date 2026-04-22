using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Text.RegularExpressions;
using System.IO;

public class ProfileCreateValidator : MonoBehaviour
{
    [Header("Inputs")]
    public TMP_InputField nameInputField;
    public AvatarSelectorUI avatarSelector;

    [Header("Avatar")]
    public bool hasSelectedAvatar = false;

    [Header("Button")]
    public GameObject continueButton;

    public GameObject LoadingScene;

    [Header("Global Error UI")]
    public GameObject globalBugPanel; 
    public TMP_Text globalBugText;
    private Coroutine hideErrorCoroutine;

    [Header("Validation Settings")]
    [SerializeField] private int minPlayerNameLength = 5;
    [SerializeField] private int maxNameLength = 13;
    [SerializeField] private int maxRepeatingChars = 3;

    private string customAvatarPath;

    private void Start()
    {
        customAvatarPath = Application.persistentDataPath + "/customAvatar.png";

        if (continueButton != null) continueButton.SetActive(false);
        
        if (nameInputField != null) 
        {
            nameInputField.characterLimit = maxNameLength;
            nameInputField.onValueChanged.AddListener(OnNameInputChanged);
        }
        HideError();
    }

    private void OnNameInputChanged(string input)
    {
        if (input.Contains(" "))
        {
            ShowGlobalError("Tên không được chứa dấu cách!");
            nameInputField.text = input.Replace(" ", "");
        }
    }

    public void OnClickContinue()
    {
        string inputName = nameInputField.text;

        if (ValidateInput(inputName, "Họ & Tên", minPlayerNameLength))
        {
            HideError();

            ProfileDataManager.SaveProfile(inputName, ProfileDataManager.AvatarIndex);
            PlayerPrefs.SetString("PlayerName", inputName);
            PlayerPrefs.SetInt("PlayerAvatarIndex", ProfileDataManager.AvatarIndex);
            PlayerPrefs.Save();

            StartCoroutine(LoadSceneSequence("MainMenu"));
        }
    }

    public void OnClickGuestLogin()
    {
        HideError();

        int randomNum = Random.Range(1000, 10000);
        string guestName = "Guest" + randomNum;

        if (nameInputField != null) 
        {
            nameInputField.text = guestName;
        }

        int finalAvatarIndex = hasSelectedAvatar ? ProfileDataManager.AvatarIndex : 0;

        ProfileDataManager.SaveProfile(guestName, finalAvatarIndex);
        PlayerPrefs.SetString("PlayerName", guestName);
        PlayerPrefs.SetInt("PlayerAvatarIndex", finalAvatarIndex); 
        PlayerPrefs.Save();

        StartCoroutine(LoadSceneSequence("MainMenu"));
    }

    public void ImportAvatarFromPC()
    {
        #if UNITY_EDITOR
        string path = UnityEditor.EditorUtility.OpenFilePanel("Chọn ảnh Avatar", "", "png,jpg,jpeg");
        
        if (!string.IsNullOrEmpty(path))
        {
            LoadImageFromPath(path);
        }
        #else
        ShowGlobalError("Chức năng tải ảnh từ máy tính chỉ hoạt động trong Editor hoặc cần cài thêm Plugin khi Build game!");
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
                
                if (avatarSelector != null && avatarSelector.currentAvatarImage != null)
                {
                    avatarSelector.currentAvatarImage.sprite = customSprite;
                    
                    if (avatarSelector.avatarSelectPanel != null)
                        avatarSelector.avatarSelectPanel.SetActive(false);
                }


                File.WriteAllBytes(customAvatarPath, imageBytes);

                ProfileDataManager.AvatarIndex = -1;
                SetAvatarSelected(); 
            }
            else
            {
                ShowGlobalError("Không thể đọc được file ảnh này!");
            }
        }
    }

    private bool ValidateInput(string text, string fieldName, int minLength)
    {
        if (string.IsNullOrEmpty(text))
        {
            ShowGlobalError($"Vui lòng nhập {fieldName}!");
            return false;
        }

        if (text.Contains(" "))
        {
            ShowGlobalError($"{fieldName} không được chứa khoảng trắng (dấu cách)!");
            return false;
        }

        if (text.Length < minLength)
        {
            ShowGlobalError($"{fieldName} quá ngắn (Tối thiểu {minLength} ký tự)!");
            return false;
        }

        if (!Regex.IsMatch(text, "^[a-zA-Z0-9_]*$"))
        {
            ShowGlobalError($"{fieldName} không được chứa ký tự đặc biệt!");
            return false;
        }

        string spamPattern = @"(\w)\1{" + maxRepeatingChars + ",}";
        if (Regex.IsMatch(text, spamPattern))
        {
            ShowGlobalError($"{fieldName} không được lặp lại quá nhiều ký tự!");
            return false;
        }

        return true;
    }

    private void ShowGlobalError(string message)
    {
        if (globalBugPanel != null)
        {
            if (hideErrorCoroutine != null) StopCoroutine(hideErrorCoroutine);

            globalBugPanel.SetActive(true);
            globalBugPanel.transform.SetAsLastSibling();

            if (globalBugText != null)
            {
                globalBugText.text = message;
            }

            hideErrorCoroutine = StartCoroutine(AutoHideError(3f));
        }
    }

    IEnumerator AutoHideError(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideError();
    }

    public void OnCloseBugPanel()
    {
        HideError();
    }

    private void HideError()
    {
        if (globalBugPanel != null) globalBugPanel.SetActive(false);
        if (hideErrorCoroutine != null) StopCoroutine(hideErrorCoroutine);
        hideErrorCoroutine = null;
    }

    IEnumerator LoadSceneSequence(string sceneName)
    {
        if (LoadingScene != null) LoadingScene.SetActive(true);
        yield return new WaitForSecondsRealtime(0.5f); 

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        float minLoadTime = 2f;
        float timer = 0f;
        
        while (!operation.isDone)
        {
            timer += Time.unscaledDeltaTime;
            
            if (operation.progress >= 0.9f && timer >= minLoadTime)
            {
                operation.allowSceneActivation = true;
            }
            yield return null;
        }
    }

    private void Update()
    {
        bool hasName = !string.IsNullOrEmpty(nameInputField.text);
        bool canContinue = hasName && hasSelectedAvatar;
        if (continueButton != null) continueButton.SetActive(canContinue);
    }

    public void SetAvatarSelected()
    {
        hasSelectedAvatar = true;
    }
}