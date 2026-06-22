using UnityEngine;
using TMPro;
using System.Text.RegularExpressions;
using PlayFab;
using PlayFab.ClientModels;

public class RegisterManager : MonoBehaviour
{
    public static RegisterManager Instance;

    [Header("Register UI References")]
    public TMP_InputField regUsernameInput;
    public TMP_InputField regIdInput;
    public TMP_InputField regEmailInput;
    public TMP_InputField regPasswordInput;
    public TMP_InputField regConfirmInput;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void ResetRegisterInputs()
    {
        if (regUsernameInput != null) regUsernameInput.text = "";
        if (regIdInput != null) regIdInput.text = "";
        if (regEmailInput != null) regEmailInput.text = "";
        if (regPasswordInput != null) regPasswordInput.text = "";
        if (regConfirmInput != null) regConfirmInput.text = "";
    }

    public void OnRegisterButtonClicked()
    {
        string displayName = regUsernameInput != null ? regUsernameInput.text.Trim() : "";
        string idName = regIdInput != null ? regIdInput.text.Trim() : "";
        string email = regEmailInput != null ? regEmailInput.text.Trim() : "";
        string pass = regPasswordInput != null ? regPasswordInput.text : "";
        string confirmPass = regConfirmInput != null ? regConfirmInput.text : "";

        if (string.IsNullOrEmpty(displayName))
        {
            LoginManager.Instance.ShowError("Vui lòng nhập Tên người dùng!");
            return;
        }
        if (displayName.Length < 3 || displayName.Length > 20)
        {
            LoginManager.Instance.ShowError("Tên người dùng phải từ 3 đến 20 ký tự!");
            return;
        }

        if (string.IsNullOrEmpty(idName))
        {
            LoginManager.Instance.ShowError("Vui lòng nhập ID đăng nhập!");
            return;
        }
        if (idName.Length < 3 || idName.Length > 16)
        {
            LoginManager.Instance.ShowError("ID đăng nhập phải từ 3 đến 16 ký tự!");
            return;
        }
        if (!Regex.IsMatch(idName, "^[a-zA-Z0-9_]+$"))
        {
            LoginManager.Instance.ShowError("ID đăng nhập không chứa ký tự đặc biệt/khoảng trắng!");
            return;
        }

        if (string.IsNullOrEmpty(email))
        {
            LoginManager.Instance.ShowError("Vui lòng nhập Email!");
            return;
        }
        if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            LoginManager.Instance.ShowError("Định dạng Email không hợp lệ!");
            return;
        }

        if (string.IsNullOrEmpty(pass))
        {
            LoginManager.Instance.ShowError("Vui lòng nhập Mật khẩu!");
            return;
        }
        if (pass.Length < 8)
        {
            LoginManager.Instance.ShowError("Mật khẩu phải dài ít nhất 8 ký tự!");
            return;
        }
        if (!Regex.IsMatch(pass, "[a-zA-Z]") || !Regex.IsMatch(pass, "[0-9]"))
        {
            LoginManager.Instance.ShowError("Mật khẩu phải bao gồm ít nhất 1 chữ cái và 1 chữ số!");
            return;
        }

        if (pass != confirmPass)
        {
            LoginManager.Instance.ShowError("Mật khẩu xác nhận không trùng khớp!");
            return;
        }

        LoginManager.Instance.ShowError("Đang kết nối đến máy chủ...");

        var request = new RegisterPlayFabUserRequest
        {
            Username = idName,
            Email = email,
            Password = pass,
            DisplayName = displayName
        };

        PlayFabClientAPI.RegisterPlayFabUser(request, OnRegisterSuccess, OnRegisterError);
    }

    private void OnRegisterSuccess(RegisterPlayFabUserResult result)
    {
        LoginManager.Instance.ShowLoginPanel(true);
        LoginManager.Instance.usernameInput.text = regIdInput.text; 
        LoginManager.Instance.ShowError("Tạo tài khoản thành công! Vui lòng đăng nhập.");
    }

    private void OnRegisterError(PlayFabError error)
    {
        string errorMessage = "Lỗi đăng ký!";
        
        if (error.Error == PlayFabErrorCode.UsernameNotAvailable) errorMessage = "ID Đăng nhập này đã có người sử dụng!";
        else if (error.Error == PlayFabErrorCode.EmailAddressNotAvailable) errorMessage = "Email này đã được đăng ký!";
        else if (error.Error == PlayFabErrorCode.InvalidEmailAddress) errorMessage = "Email không hợp lệ!";
        else errorMessage = error.ErrorMessage; 

        LoginManager.Instance.ShowError(errorMessage);
    }
}