using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class ProfileCreateValidator : MonoBehaviour
{
    [Header("Inputs")]
    public TMP_InputField nameInputField;
    public AvatarSelectorUI avatarSelector;

    [Header("Avatar")]
    public bool hasSelectedAvatar = false;

    [Header("Button")]
    public GameObject continueButton;

    private void Start()
    {
        continueButton.SetActive(false);
    }

    public void OnClickContinue()
    {
        ProfileDataManager.SaveProfile(nameInputField.text, ProfileDataManager.AvatarIndex);
        SceneManager.LoadScene("MainMenu");
    }


    private void Update()
    {
        bool hasName = !string.IsNullOrEmpty(nameInputField.text);
        bool canContinue = hasName && hasSelectedAvatar;
        continueButton.SetActive(canContinue);
    }

    public void SetAvatarSelected()
    {
        hasSelectedAvatar = true;
    }
}
