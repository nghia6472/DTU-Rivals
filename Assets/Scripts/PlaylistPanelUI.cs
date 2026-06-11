using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Collections;

[RequireComponent(typeof(CanvasGroup))]
public class PlaylistPanelUI : MonoBehaviour
{
    [SerializeField] private GameObject songItemPrefab;
    [SerializeField] private Transform container;
    [SerializeField] private float animationDuration = 0.2f;

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Coroutine currentAnim;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();
    }

    private void OnEnable()
    {
        PopulatePlaylist();
        
        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(AnimateOpen());
    }

    private void PopulatePlaylist()
    {
        if (container == null || songItemPrefab == null || BackgroundMusicManager.Instance == null) return;

        foreach (Transform child in container)
        {
            Destroy(child.gameObject);
        }

        List<AudioClip> songs = BackgroundMusicManager.Instance.GetPlaylist();
        int currentIndex = BackgroundMusicManager.Instance.GetCurrentTrackIndex();

        for (int i = 0; i < songs.Count; i++)
        {
            int index = i;
            GameObject item = Instantiate(songItemPrefab, container);
            item.transform.localScale = Vector3.one;

            TMP_Text textComponent = item.GetComponentInChildren<TMP_Text>();
            if (textComponent != null)
            {
                if (i == currentIndex)
                {
                    textComponent.text = "<color=#E23822>♪ " + songs[i].name + "</color>";
                }
                else
                {
                    textComponent.text = songs[i].name;
                }
            }

            Button btn = item.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => {
                    BackgroundMusicManager.Instance.PlayTrack(index);
                    ClosePanel();
                });
            }
        }
    }

    public void ClosePanel()
    {
        if (!gameObject.activeInHierarchy) return;
        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(AnimateClose());
    }

    private IEnumerator AnimateOpen()
    {
        rectTransform.localScale = new Vector3(0.1f, 0.1f, 1f);
        canvasGroup.alpha = 0f;

        float time = 0f;
        while (time < animationDuration)
        {
            time += Time.unscaledDeltaTime;
            float t = time / animationDuration;

            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            rectTransform.localScale = Vector3.Lerp(new Vector3(0.1f, 0.1f, 1f), Vector3.one, easeT);
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, easeT);
            yield return null;
        }

        rectTransform.localScale = Vector3.one;
        canvasGroup.alpha = 1f;
    }

    private IEnumerator AnimateClose()
    {
        float time = 0f;
        Vector3 startScale = rectTransform.localScale;
        float startAlpha = canvasGroup.alpha;

        while (time < animationDuration)
        {
            time += Time.unscaledDeltaTime;
            float t = time / animationDuration;

            float easeT = t * t * t; 

            rectTransform.localScale = Vector3.Lerp(startScale, new Vector3(0.1f, 0.1f, 1f), easeT);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, easeT);
            yield return null;
        }

        gameObject.SetActive(false);
    }
}