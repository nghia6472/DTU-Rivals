using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hieu ung nhan nut cho UI Button phang, goc vuong (nut Login / Exit cua DTU Rivals).
/// Gan truc tiep len GameObject co component Button. KHONG can tao them Image nao.
///
/// - Nhan xuong : nut thu nho nhe + toi mau nhe (cam giac "an" xuong)
/// - Tha ra     : bat nay nhe (overshoot) roi ve kich thuoc goc
/// - Click      : chop sang vang-kem (flash) + vet sang quet ngang (shine) CHI nam trong khung nut
///                + particle va am thanh (tuy chon)
///
/// Dung unscaledDeltaTime nen van chay khi game pause (Time.timeScale = 0).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class ButtonClickEffect : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Target")]
    [Tooltip("Doi tuong se scale. De trong = chinh GameObject nay.")]
    [SerializeField] private RectTransform target;
    [Tooltip("Graphic de doi mau khi nhan (Image cua nut). De trong = tu tim.")]
    [SerializeField] private Graphic tintGraphic;

    [Header("Press (nhan xuong)")]
    [SerializeField, Range(0.85f, 1f)] private float pressedScale = 0.96f;
    [SerializeField] private float pressDuration = 0.06f;
    [SerializeField] private bool useTint = true;
    [Tooltip("Nhan vao mau goc. Xam nhe = toi di mot chut, hop voi nut phang.")]
    [SerializeField] private Color pressedTint = new Color(0.86f, 0.86f, 0.86f, 1f);

    [Header("Release (tha ra)")]
    [Tooltip("Do bat nay khi tha ra. 1 = khong nay.")]
    [SerializeField, Range(1f, 1.15f)] private float overshootScale = 1.04f;
    [SerializeField] private float releaseDuration = 0.16f;

    [Header("Flash + Shine (khi click)")]
    [SerializeField] private bool useFlash = true;
    [SerializeField] private bool useShine = true;
    [Tooltip("Mau anh sang vang kem, hop voi anh den long/ruc vang cua game.")]
    [SerializeField] private Color glowColor = new Color(1f, 0.92f, 0.72f, 1f);
    [SerializeField, Range(0f, 1f)] private float flashAlpha = 0.28f;
    [SerializeField] private float flashDuration = 0.22f;
    [SerializeField, Range(0f, 1f)] private float shineAlpha = 0.40f;
    [SerializeField, Range(0.1f, 0.6f)] private float shineWidthRatio = 0.25f;
    [SerializeField] private float shineAngle = 20f;
    [SerializeField] private float shineDuration = 0.35f;

    [Header("Particle (tuy chon)")]
    [Tooltip("ParticleSystem nho (tia sang vang). Se phat tai vi tri con tro.")]
    [SerializeField] private ParticleSystem clickParticles;

    [Header("Audio (tuy chon)")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 1f;
    [Tooltip("De trong = phat tai vi tri Camera.main.")]
    [SerializeField] private AudioSource audioSource;

    [Header("Click timing")]
    [Tooltip("BAT neu nut bam xong la doi man hinh / an panel / load scene ngay (vd: Play Game, Options). " +
             "Script se cho hieu ung chay xong roi moi goi onClick cua nut.")]
    [SerializeField] private bool delayClickAction = true;
    [Tooltip("Thoi gian cho (giay) truoc khi goi onClick, de nhin thay hieu ung.")]
    [SerializeField, Range(0.05f, 0.5f)] private float clickActionDelay = 0.18f;

    private bool pendingClick;
    private Button button;
    private Button.ButtonClickedEvent stashedOnClick;
    private Coroutine restoreOnClickRoutine;
    private static readonly Button.ButtonClickedEvent EmptyOnClick = new Button.ButtonClickedEvent();
    private Vector3 baseScale;
    private Color baseTint;
    private bool isPressed;
    private Canvas rootCanvas;

    private Coroutine scaleRoutine;
    private Coroutine flashRoutine;
    private Coroutine shineRoutine;

    // FX tu dong tao luc runtime
    private RectTransform fxRoot;
    private Image flashImage;
    private RectTransform shineRect;
    private Image shineImage;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (target == null) target = transform as RectTransform;
        if (tintGraphic == null) tintGraphic = GetComponent<Graphic>();

        if (!delayClickAction && button.transition == Selectable.Transition.Animation)
        {
            Debug.LogWarning("[ButtonClickEffect] '" + name + "': Button Transition dang la Animation, " +
                             "Animator co the de len scale cua hieu ung. Doi Transition thanh None.", this);
        }

        baseScale = target.localScale;
        if (tintGraphic != null) baseTint = tintGraphic.color;
        rootCanvas = GetComponentInParent<Canvas>();

        if (useFlash || useShine) BuildFx();
    }

    private void OnEnable()
    {
        pendingClick = false;
        RestoreStashedOnClick();
    }

    private void OnDisable()
    {
        // Reset de nut khong bi ket o trang thai nhan khi bi tat/doi man hinh
        StopAllCoroutines();
        restoreOnClickRoutine = null;
        pendingClick = false;
        RestoreStashedOnClick();
        scaleRoutine = flashRoutine = shineRoutine = null;
        isPressed = false;

        if (target != null) target.localScale = baseScale;
        if (tintGraphic != null) tintGraphic.color = baseTint;
        HideFx();
    }

    // ---------------- Pointer events ----------------

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanInteract()) return;
        if (delayClickAction && eventData.button == PointerEventData.InputButton.Left)
            StashOnClick();

        isPressed = true;

        // Khong cho click (delay tat): chop sang ngay luc nhan xuong de van kip nhin thay
        if (!delayClickAction) PlayClickFx();

        RestartRoutine(ref scaleRoutine, PressRoutine());
        if (useTint && tintGraphic != null) tintGraphic.color = baseTint * pressedTint;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isPressed) Release();
        if (stashedOnClick != null && gameObject.activeInHierarchy)
        {
            if (restoreOnClickRoutine != null) StopCoroutine(restoreOnClickRoutine);
            restoreOnClickRoutine = StartCoroutine(RestoreOnClickNextFrame());
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Keo con tro ra khoi nut khi dang giu -> tra ve binh thuong
        if (isPressed) Release();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            RestoreStashedOnClick();

        if (eventData.button != PointerEventData.InputButton.Left || !CanInteract() || pendingClick) return;

        PlaySound();
        if (delayClickAction) PlayClickFx();
        PlayParticles(eventData);

        if (delayClickAction && gameObject.activeInHierarchy)
            StartCoroutine(InvokeClickAfterDelay());
    }

    private void PlayClickFx()
    {
        if (useFlash && flashImage != null) RestartRoutine(ref flashRoutine, FlashRoutine());
        if (useShine && shineRect != null) RestartRoutine(ref shineRoutine, ShineRoutine());
    }

    private IEnumerator InvokeClickAfterDelay()
    {
        pendingClick = true;

        float w = 0f;
        while (w < clickActionDelay)
        {
            w += Time.unscaledDeltaTime;
            yield return null;
        }

        pendingClick = false;
        RestoreStashedOnClick();
        if (button != null && button.interactable) button.onClick.Invoke();
    }

    // ---------------- Scale ----------------

    private void Release()
    {
        isPressed = false;
        if (useTint && tintGraphic != null) tintGraphic.color = baseTint;
        if (!gameObject.activeInHierarchy) return;

        RestartRoutine(ref scaleRoutine, ReleaseRoutine());
    }

    private IEnumerator PressRoutine()
    {
        yield return TweenScale(target.localScale, baseScale * pressedScale, pressDuration);
        scaleRoutine = null;
    }

    private IEnumerator ReleaseRoutine()
    {
        // Pha 1: bat len qua kich thuoc goc (overshoot)
        Vector3 peak = baseScale * overshootScale;
        yield return TweenScale(target.localScale, peak, releaseDuration * 0.4f);
        // Pha 2: lang ve kich thuoc goc
        yield return TweenScale(peak, baseScale, releaseDuration * 0.6f);
        scaleRoutine = null;
    }

    private IEnumerator TweenScale(Vector3 from, Vector3 to, float duration)
    {
        duration = Mathf.Max(0.01f, duration);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;
            target.localScale = Vector3.LerpUnclamped(from, to, EaseOutQuad(Mathf.Clamp01(t)));
            yield return null;
        }
        target.localScale = to;
    }

    // ---------------- Flash + Shine ----------------

    private void BuildFx()
    {
        // Khung ClickFX phu kin nut, RectMask2D cat moi thu nam ngoai khung nut
        var go = new GameObject("ClickFX", typeof(RectTransform), typeof(RectMask2D), typeof(LayoutElement));
        fxRoot = go.GetComponent<RectTransform>();
        fxRoot.SetParent(target, false);
        fxRoot.anchorMin = Vector2.zero;
        fxRoot.anchorMax = Vector2.one;
        fxRoot.offsetMin = Vector2.zero;
        fxRoot.offsetMax = Vector2.zero;
        go.GetComponent<LayoutElement>().ignoreLayout = true; // khong bi Layout Group keo

        if (useFlash)
        {
            flashImage = CreateFxImage("Flash", fxRoot);
            var r = flashImage.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        if (useShine)
        {
            shineImage = CreateFxImage("Shine", fxRoot);
            shineRect = shineImage.rectTransform;
            shineRect.anchorMin = new Vector2(0f, 0.5f);
            shineRect.anchorMax = new Vector2(0f, 0.5f);
            shineRect.pivot = new Vector2(0.5f, 0.5f);
            shineRect.localRotation = Quaternion.Euler(0f, 0f, shineAngle);
        }

        HideFx();
    }

    private Image CreateFxImage(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.raycastTarget = false; // khong chan click cua nut
        return img;
    }

    private void HideFx()
    {
        if (flashImage != null) SetAlpha(flashImage, 0f);
        if (shineImage != null) SetAlpha(shineImage, 0f);
    }

    private IEnumerator FlashRoutine()
    {
        float t = 0f;
        float d = Mathf.Max(0.01f, flashDuration);
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / d;
            float k = Mathf.Clamp01(t);
            SetAlpha(flashImage, Mathf.Lerp(flashAlpha, 0f, EaseOutQuad(k)));
            yield return null;
        }
        SetAlpha(flashImage, 0f);
        flashRoutine = null;
    }

    private IEnumerator ShineRoutine()
    {
        Rect rect = target.rect;
        float barWidth = rect.width * shineWidthRatio;
        shineRect.sizeDelta = new Vector2(barWidth, rect.height * 2.5f); // cao hon de phu het khi nghieng

        float startX = -barWidth;
        float endX = rect.width + barWidth;

        float t = 0f;
        float d = Mathf.Max(0.01f, shineDuration);
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / d;
            float k = Mathf.Clamp01(t);
            shineRect.anchoredPosition = new Vector2(Mathf.Lerp(startX, endX, EaseOutQuad(k)), 0f);

            // Mo dan o hai dau de vet sang muot
            float fade = Mathf.Sin(k * Mathf.PI);
            SetAlpha(shineImage, shineAlpha * fade);
            yield return null;
        }
        SetAlpha(shineImage, 0f);
        shineRoutine = null;
    }

    private void SetAlpha(Image img, float a)
    {
        Color c = glowColor;
        c.a = a;
        img.color = c;
    }

    // ---------------- Particle / Audio ----------------

    private void PlayParticles(PointerEventData eventData)
    {
        if (clickParticles == null) return;

        Camera cam = (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? rootCanvas.worldCamera
            : null;

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                target, eventData.position, cam, out Vector3 worldPos))
        {
            clickParticles.transform.position = worldPos;
        }
        clickParticles.Play();
    }

    private void PlaySound()
    {
        if (clickSound == null) return;

        if (audioSource != null)
            audioSource.PlayOneShot(clickSound, clickVolume);
        else if (Camera.main != null)
            AudioSource.PlayClipAtPoint(clickSound, Camera.main.transform.position, clickVolume);
    }

    // ---------------- Helpers ----------------

    private void StashOnClick()
    {
        if (button == null || stashedOnClick != null) return;
        stashedOnClick = button.onClick;
        button.onClick = EmptyOnClick;
    }

    private void RestoreStashedOnClick()
    {
        if (restoreOnClickRoutine != null)
        {
            StopCoroutine(restoreOnClickRoutine);
            restoreOnClickRoutine = null;
        }
        if (button != null && stashedOnClick != null)
        {
            button.onClick = stashedOnClick;
            stashedOnClick = null;
        }
    }

    private IEnumerator RestoreOnClickNextFrame()
    {
        yield return null;
        restoreOnClickRoutine = null;
        RestoreStashedOnClick();
    }

    private void RestartRoutine(ref Coroutine routine, IEnumerator next)
    {
        if (!gameObject.activeInHierarchy) return;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(next);
    }

    private bool CanInteract()
    {
        if (button == null || !gameObject.activeInHierarchy || !button.interactable) return false;

        // Ton trong CanvasGroup (interactable = false) cua cac panel cha
        Transform tr = transform;
        while (tr != null)
        {
            if (tr.TryGetComponent(out CanvasGroup cg))
            {
                if (!cg.interactable) return false;
                if (cg.ignoreParentGroups) break;
            }
            tr = tr.parent;
        }
        return true;
    }

    private static float EaseOutQuad(float x) => 1f - (1f - x) * (1f - x);

#if UNITY_EDITOR
    private void Reset()
    {
        target = transform as RectTransform;
        tintGraphic = GetComponent<Graphic>();
    }
#endif
}