using System.Collections;
using UnityEngine.UI;
using UnityEngine;

/// <summary>
/// Hieu ung hien / an cho o thong bao (MenssagesPanel) o goc tren ben phai man hinh dang nhap.
/// THAY THE hoan toan AutoDisable (tu an sau X giay) + Animator cu.
///
/// Khi panel duoc SetActive(true):
///   1. Truot nhe tu tren xuong + hien dan (fade) + bat nay
///   2. Icon "?" bung ra (pop), panel rung nhe de bao loi
///   3. Giu hien thi 'holdTime' giay
///   4. Mo dan + truot len roi tu SetActive(false)
///
/// Chay bang unscaledDeltaTime nen van hoat dong khi game pause.
/// Code cu chi can gan text roi SetActive(true) la hieu ung tu chay, khong can doi gi.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class MessagePanelAnimator : MonoBehaviour
{
    [Header("Timing (giay)")]
    [Tooltip("Thoi gian giu thong bao tren man hinh, khong tinh luc hien/an.")]
    [SerializeField] private float holdTime = 2f;
    [SerializeField] private float inDuration = 0.30f;
    [SerializeField] private float outDuration = 0.22f;

    [Header("Motion")]
    [Tooltip("Panel truot tu vi tri (goc + offset) ve vi tri goc. (0, 40) = truot tu tren xuong.")]
    [SerializeField] private Vector2 slideOffset = new Vector2(0f, 40f);
    [Tooltip("Ti le scale luc bat dau (so voi scale goc).")]
    [SerializeField, Range(0.7f, 1f)] private float startScale = 0.92f;

    [Header("Rung bao loi")]
    [SerializeField] private bool shakeOnShow = true;
    [SerializeField] private float shakeStrength = 8f;
    [SerializeField] private float shakeDuration = 0.35f;
    [SerializeField] private int shakeCycles = 4;

    [Header("Icon (InfoIcon)")]
    [Tooltip("Icon dau '?' ben trai. Se bung ra (pop) khi panel hien. De trong = bo qua.")]
    [SerializeField] private RectTransform icon;
    [SerializeField] private float iconPopDuration = 0.35f;

    [Header("Text (tuy chon)")]
    [Tooltip("Dung cho ham Show(string). De trong neu code cu tu gan text.")]
    [SerializeField] private Text messageText;

    [Header("Khac")]
    [Tooltip("Tat Animator cu tren panel de khong tranh chap voi script nay.")]
    [SerializeField] private bool disableOldAnimator = true;

    private RectTransform rect;
    private CanvasGroup group;
    private Animator animator;

    private Vector2 basePos;
    private Vector3 baseScale;
    private Vector3 iconBaseScale = Vector3.one;
    private Vector2 currentSlide;   // 0 = o vi tri goc, 1 = o vi tri offset
    private float shakeX;
    private bool initialized;

    // ---------------- Unity ----------------

    private void Awake()
    {
        Init();
    }

    private void OnEnable()
    {
        Init();
        Play();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (!initialized) return;

        // Tra ve trang thai sach de lan SetActive(true) sau chay lai tu dau
        shakeX = 0f;
        currentSlide = Vector2.zero;
        rect.anchoredPosition = basePos;
        rect.localScale = baseScale;
        group.alpha = 1f;
        if (icon != null) icon.localScale = iconBaseScale;
    }

    // ---------------- Public API ----------------

    /// <summary>Hien thong bao moi (tu bat panel, hoac chay lai neu dang hien).</summary>
    public void Show(string message = null)
    {
        Init();
        if (messageText != null && message != null) messageText.text = message;

        if (!gameObject.activeSelf) gameObject.SetActive(true); // OnEnable se Play()
        else Play();                                            // dang hien -> chay lai, reset thoi gian
    }

    /// <summary>An ngay bang hieu ung mo dan.</summary>
    public void Hide()
    {
        if (!gameObject.activeInHierarchy) return;
        StopAllCoroutines();
        shakeX = 0f;
        StartCoroutine(OutRoutine());
    }

    /// <summary>Chay lai hieu ung (dung khi bao loi lien tiep ma panel van dang bat).</summary>
    public void Play()
    {
        StopAllCoroutines();
        StartCoroutine(Sequence());
    }

    // ---------------- Setup ----------------

    private void Init()
    {
        if (initialized) return;

        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;   // o thong bao khong chan click vao form

        basePos = rect.anchoredPosition;
        baseScale = rect.localScale;
        if (icon != null) iconBaseScale = icon.localScale;

        if (disableOldAnimator)
        {
            animator = GetComponent<Animator>();
            if (animator != null) animator.enabled = false;
        }

        initialized = true;
    }

    // ---------------- Animation ----------------

    private IEnumerator Sequence()
    {
        // Trang thai bat dau
        shakeX = 0f;
        currentSlide = slideOffset;
        ApplyPose(0f);
        if (icon != null) icon.localScale = Vector3.zero;

        if (icon != null) StartCoroutine(IconPop(inDuration * 0.5f));
        if (shakeOnShow) StartCoroutine(Shake(inDuration * 0.6f));

        // 1) Hien: truot xuong + fade in + bat nay
        float t = 0f;
        float d = Mathf.Max(0.01f, inDuration);
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / d;
            ApplyPose(Mathf.Clamp01(t));
            yield return null;
        }
        ApplyPose(1f);

        // 2) Giu
        float wait = 0f;
        while (wait < holdTime)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }

        // 3) An
        yield return OutRoutine();
    }

    /// <summary>k: 0 -> 1 la tien do luc hien.</summary>
    private void ApplyPose(float k)
    {
        float back = EaseOutBack(k);

        // Slide: tu offset ve 0 (back > 1 mot chut tao hieu ung nay)
        currentSlide = slideOffset * (1f - back);
        SetPos();

        group.alpha = EaseOutCubic(k);
        rect.localScale = Vector3.LerpUnclamped(baseScale * startScale, baseScale, back);
    }

    private IEnumerator OutRoutine()
    {
        float t = 0f;
        float d = Mathf.Max(0.01f, outDuration);
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / d;
            float e = EaseInQuad(Mathf.Clamp01(t));

            currentSlide = slideOffset * e;   // truot nguoc len tren
            SetPos();
            group.alpha = 1f - e;
            rect.localScale = Vector3.Lerp(baseScale, baseScale * startScale, e);
            yield return null;
        }

        gameObject.SetActive(false);
    }

    private IEnumerator Shake(float delay)
    {
        yield return WaitUnscaled(delay);

        float t = 0f;
        float d = Mathf.Max(0.01f, shakeDuration);
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / d;
            float k = Mathf.Clamp01(t);
            float damper = 1f - k;
            shakeX = Mathf.Sin(k * shakeCycles * Mathf.PI * 2f) * shakeStrength * damper;
            SetPos();
            yield return null;
        }

        shakeX = 0f;
        SetPos();
    }

    private IEnumerator IconPop(float delay)
    {
        yield return WaitUnscaled(delay);

        float t = 0f;
        float d = Mathf.Max(0.01f, iconPopDuration);
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / d;
            icon.localScale = iconBaseScale * EaseOutBack(Mathf.Clamp01(t));
            yield return null;
        }
        icon.localScale = iconBaseScale;
    }

    // ---------------- Helpers ----------------

    private void SetPos()
    {
        rect.anchoredPosition = basePos + currentSlide + new Vector2(shakeX, 0f);
    }

    private static IEnumerator WaitUnscaled(float seconds)
    {
        float w = 0f;
        while (w < seconds)
        {
            w += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    private static float EaseInQuad(float x) => x * x;

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

#if UNITY_EDITOR
    // Tu tim icon va text khi Add Component
    private void Reset()
    {
        var iconTf = transform.Find("InfoIcon");
        if (iconTf != null) icon = iconTf as RectTransform;
        messageText = GetComponentInChildren<Text>(true);
    }
#endif
}