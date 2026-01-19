using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class AvatarSelectorUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject avatarSelectPanel;   
    public Image currentAvatarImage;

    public Animator animator;
    public ProfileCreateValidator validator;

    private int currentAvatarIndex = -1;

    private void Awake()
    {
        if (avatarSelectPanel != null)
            avatarSelectPanel.SetActive(false);
    }

    private void Start()
    {
        animator.SetBool("isStart",true);
    }

    public void OpenPanel()
    {
        if (avatarSelectPanel != null)
            avatarSelectPanel.SetActive(true);
    }


    public void SelectAvatar(int index)
    {
        if (index < 0 || index >= AvatarDatabase.Instance.avatars.Length)
        {
            Debug.LogError("Avatar index không hợp lệ: " + index);
            return;
        }

        currentAvatarIndex = index;
        currentAvatarImage.sprite = AvatarDatabase.Instance.avatars[index];


        ProfileDataManager.AvatarIndex = index;

        avatarSelectPanel.SetActive(false);
        animator.SetBool("isStart", false);
      
        if (validator != null)
        {
            validator.SetAvatarSelected();
        }
    }

    public int GetSelectedAvatarIndex()
    {
        return currentAvatarIndex;
    }
}
