using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static System.TimeZoneInfo;

public class MainMenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject MainMenuPanel;
    public GameObject OptionsPanel;
    public GameObject VideoPanel;
    public GameObject AudioPanel;
    public GameObject ControlsPanel;
    public GameObject KeyBindingPanel;

    [Header("Label")]
    public TextMeshProUGUI labelText;
    public GameObject LabelPanelTop;
    public GameObject LabelPanelBottom;

    private GameObject currentPanel;

    public Animator animator;

    private void Start()
    {
        ShowMainMenu();
    }

    // ================= CORE =================

    void HideAllPanels()
    {
        MainMenuPanel.SetActive(false);
        OptionsPanel.SetActive(false);
        VideoPanel.SetActive(false);
        AudioPanel.SetActive(false);
        ControlsPanel.SetActive(false);
        KeyBindingPanel.SetActive(false);
    }

    void ShowPanel(GameObject panel, string title = "")
    {
        HideAllPanels();

        panel.SetActive(true);
        currentPanel = panel;

        if (string.IsNullOrEmpty(title))
        {
            LabelPanelTop.SetActive(false);
            LabelPanelBottom.SetActive(false);
        }
        else
        {
            LabelPanelTop.SetActive(true);
            LabelPanelBottom.SetActive(true);
            labelText.SetText(title);
        }
    }


    // ================= MAIN =================

    public void ShowMainMenu()
    {
        ShowPanel(MainMenuPanel);
    }

    public void OpenOptionsPanel()
    {
        ShowPanel(OptionsPanel, "OPTIONS");
        animator.SetBool("Open",true);
    }

    public void OpenAudioPanel()
    {
        
        StartCoroutine(CloseOptionsThen(() =>
        {
            ShowPanel(AudioPanel, "Audio");
        }));

    }


    public void OpenVideoPanel()
    {
        
        StartCoroutine(CloseOptionsThen(() =>
        {
            ShowPanel(VideoPanel, "Video");
        }));
    }

    public void OpenControlPanel()
    {
        
        StartCoroutine(CloseOptionsThen(() =>
        {
            ShowPanel(ControlsPanel, "Controls");
        }));
    }

    public void OpenKeyBindingPanel()
    {
    
        StartCoroutine(CloseOptionsThen(() =>
        {
            ShowPanel(KeyBindingPanel, "Key Binding");
        }));
    }

    // ================= BACK =================

    public void Back()
    {
        if (currentPanel == OptionsPanel)
        {
            StartCoroutine(CloseOptionsThen (() =>
            {
                ShowMainMenu();
            }));
        }
        else
        {
            OpenOptionsPanel();
        }
    }


    IEnumerator CloseOptionsThen(System.Action onClosed)
    {
        animator.SetBool("Open", false);

        yield return new WaitForSeconds(0.09f); 

        onClosed?.Invoke();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Back();
        }
    }
}
