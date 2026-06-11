using UnityEngine;
using UnityEngine.UI;

public class SpinningDiscUI : MonoBehaviour
{
    [SerializeField] private float rotationSpeed = 100f;
    [SerializeField] private PlaylistPanelUI playlistPanelUI; 
    
    private Button discButton;
    private RectTransform rectTransform;

    private void Start()
    {
        discButton = GetComponent<Button>();
        rectTransform = GetComponent<RectTransform>();

        if (discButton != null)
        {
            discButton.onClick.AddListener(OnDiscClicked);
        }
    }

    private void Update()
    {
        if (BackgroundMusicManager.Instance != null && BackgroundMusicManager.Instance.IsPlaying())
        {
            rectTransform.Rotate(0f, 0f, -rotationSpeed * Time.deltaTime);
        }
    }

    private void OnDiscClicked()
    {
        if (playlistPanelUI != null)
        {
            if (playlistPanelUI.gameObject.activeSelf)
            {
                playlistPanelUI.ClosePanel();
            }
            else
            {
                playlistPanelUI.gameObject.SetActive(true);
            }
        }
    }
}