using UnityEngine;
using UnityEngine.UI;

public class AvatarItemButton : MonoBehaviour
{
    public int avatarIdex;             
    public AvatarSelectorUI selectorUI;     

    public void OnClick()
    {
        selectorUI.SelectAvatar(avatarIdex);
    }
}
