using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;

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

    private void Start()
    {
        continueButton.SetActive(false);
    }

    public void OnClickContinue()
    {
        ProfileDataManager.SaveProfile(nameInputField.text, ProfileDataManager.AvatarIndex);
        StartCoroutine(LoadSceneSequence("MainMenu"));
    }



    IEnumerator LoadSceneSequence(string sceneName)
    {
        yield return new WaitForSecondsRealtime(2f);

        LoadingScene.SetActive(true);
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        float minLoadTime = 2f;
        float timer = 0f;
        while (!operation.isDone)
        {
            timer += Time.unscaledDeltaTime;
            //Debug.Log("Loading progress: " + (operation.progress * 100f) + "%");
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
        continueButton.SetActive(canContinue);
    }

    public void SetAvatarSelected()
    {
        hasSelectedAvatar = true;
    }
}
