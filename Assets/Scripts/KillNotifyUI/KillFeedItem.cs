using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class KillFeedItem : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_Text killerText;
    public TMP_Text victimText;
    public Image weaponIcon;

    [Header("Settings")]
    public float displayTime = 4f;

    public void Setup(string killerName, string victimName, Sprite icon)
    {
        killerText.text = killerName;
        victimText.text = victimName;
        
        if (icon != null)
        {
            weaponIcon.sprite = icon;
            weaponIcon.gameObject.SetActive(true);
        }
        else
        {
            weaponIcon.gameObject.SetActive(false);
        }

        Destroy(gameObject, displayTime);
    }
}