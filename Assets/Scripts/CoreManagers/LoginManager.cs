using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Text.RegularExpressions;
using PlayFab;
using PlayFab.ClientModels;

public class LoginManager : MonoBehaviour
{
    public static LoginManager Instance;

    [Header("Panels")]
    public GameObject loginPanel;
    public GameObject registerPanel;
    
    [Header("Bug/Error Panel")]
    public GameObject bugPanel;
    public TMP_Text debugText;

    [Header("Login UI References")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput; 

    private Coroutine hideErrorCoroutine;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        HideError();
        ShowLoginPanel(false); 
        
        if (usernameInput != null)
        {
            usernameInput.text = PlayerPrefs.GetString("LastLoginID", "");
        }
    }
    
    public void ShowRegisterPanel()
    {
        if (loginPanel != null) loginPanel.SetActive(false);
        if (registerPanel != null) registerPanel.SetActive(true);
        
        ResetLoginInputs();
        if (RegisterManager.Instance != null) RegisterManager.Instance.ResetRegisterInputs();
        
        HideError();
    }

    public void ShowLoginPanel()
    {
        ShowLoginPanel(true);
    }

    public void ShowLoginPanel(bool resetInputs)
    {
        if (loginPanel != null) loginPanel.SetActive(true);
        if (registerPanel != null) registerPanel.SetActive(false);
        
        if (resetInputs) ResetLoginInputs();
        HideError();
    }

    private void ResetLoginInputs()
    {
        if (usernameInput != null) usernameInput.text = "";
        if (passwordInput != null) passwordInput.text = "";
    }

    public void OnLoginButtonClicked()
    {
    string input = usernameInput != null ? usernameInput.text.Trim() : "";
    string password = passwordInput != null ? passwordInput.text : "";

    if (string.IsNullOrEmpty(input))
    {
        ShowError("Vui lòng nhập Tài khoản hoặc Email!");
        return;
    }

    if (string.IsNullOrEmpty(password))
    {
        ShowError("Vui lòng nhập Mật khẩu!");
        return;
    }

    ShowError("Đang xác thực tài khoản...");

    if (input.Contains("@"))
    {
        var emailRequest = new LoginWithEmailAddressRequest
        {
            Email = input,
            Password = password,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetPlayerProfile = true
            }
        };
        PlayFabClientAPI.LoginWithEmailAddress(emailRequest, OnLoginSuccess, OnLoginError);
    }
    else
    {
        var usernameRequest = new LoginWithPlayFabRequest
        {
            Username = input,
            Password = password,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetPlayerProfile = true
            }
        };
        PlayFabClientAPI.LoginWithPlayFab(usernameRequest, OnLoginSuccess, OnLoginError);
    }
}

    private void OnLoginSuccess(LoginResult result)
    {
        string displayName = "Player";
        if (result.InfoResultPayload != null && result.InfoResultPayload.PlayerProfile != null)
        {
            displayName = result.InfoResultPayload.PlayerProfile.DisplayName;
        }

        PlayerPrefs.SetString("PlayerName", displayName); 
        PlayerPrefs.SetString("LastLoginID", usernameInput.text);    
        PlayerPrefs.Save();

        SceneManager.LoadScene("MainMenu"); 
    }

    private void OnLoginError(PlayFabError error)
    {
        string errorMessage = "Đăng nhập thất bại!";
        
        if (error.Error == PlayFabErrorCode.InvalidUsernameOrPassword) errorMessage = "Sai ID Đăng nhập hoặc Mật khẩu!";
        else if (error.Error == PlayFabErrorCode.AccountNotFound) errorMessage = "Tài khoản không tồn tại!";
        else errorMessage = error.ErrorMessage;

        ShowError(errorMessage);
    }

    public void OnExitButtonClicked()
    {
        Application.Quit();
    }

    public void ShowError(string message)
    {
        if (bugPanel != null)
        {
            bugPanel.transform.SetAsLastSibling();
            bugPanel.SetActive(true);

            if (hideErrorCoroutine != null) StopCoroutine(hideErrorCoroutine);
            if (debugText != null) debugText.text = message;
            hideErrorCoroutine = StartCoroutine(AutoHideError(3f));
        }
    }

    private IEnumerator AutoHideError(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideError();
    }

    public void HideError()
    {
        if (bugPanel != null) bugPanel.SetActive(false);
        if (hideErrorCoroutine != null) StopCoroutine(hideErrorCoroutine);
        hideErrorCoroutine = null;
    }
}