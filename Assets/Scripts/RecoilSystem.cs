using UnityEngine;

public class RecoilSystem : MonoBehaviour
{
    [Header("Recoil Pattern")]
    public AnimationCurve recoilCurve;

    [Header("Trạng Thái: Hipfire")]
    public Vector2 hipfireVerticalRecoil = new Vector2(1f, 2.5f);
    public Vector2 hipfireHorizontalRecoil = new Vector2(-1.5f, 1.5f);

    [Header("Trạng Thái: ADS")]
    public Vector2 adsVerticalRecoil = new Vector2(0.5f, 1.2f);
    public Vector2 adsHorizontalRecoil = new Vector2(-0.5f, 0.5f);

    [Header("Cảm giác súng (Feel Settings)")]
    [Tooltip("Tốc độ nảy lên của súng (Cao = Giật gắt, Thấp = Giật đầm)")]
    public float snappiness = 20f;
    
    [Tooltip("Tốc độ tự động hạ nòng súng.")]
    public float returnSpeed = 2f;
    
    [Tooltip("Sau bao nhiêu giây ngừng bắn thì reset lại chuỗi sấy?")]
    public float resetCooldown = 0.3f;

    private Vector3 _currentRotation;
    private Vector3 _targetRotation;
    
    private int _shotsFiredInBurst = 0;
    private float _timeSinceLastShot = 0f;

    private void Awake()
    {
        recoilCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(3f, 2.0f),
            new Keyframe(10f, 3.5f),
            new Keyframe(20f, 3.2f),
            new Keyframe(30f, 3.0f)
        );

        for (int i = 0; i < recoilCurve.keys.Length; i++)
        {
            recoilCurve.SmoothTangents(i, 0f);
        }
    }

    private void Update()
    {
        _timeSinceLastShot += Time.deltaTime;

        if (_timeSinceLastShot > resetCooldown && _shotsFiredInBurst > 0)
        {
            _shotsFiredInBurst = 0;
        }
    }

    /// <summary>
    /// </summary>
    public void GenerateRecoil(bool isAiming)
    {
        _timeSinceLastShot = 0f;

        Vector2 vertRecoil = isAiming ? adsVerticalRecoil : hipfireVerticalRecoil;
        Vector2 horzRecoil = isAiming ? adsHorizontalRecoil : hipfireHorizontalRecoil;

        float baseRecY = Random.Range(vertRecoil.x, vertRecoil.y);
        float baseRecX = Random.Range(horzRecoil.x, horzRecoil.y);

        float currentShotMarker = Mathf.Min(_shotsFiredInBurst, 30f);
        float curveMultiplier = recoilCurve.Evaluate(currentShotMarker);

        float finalRecY = baseRecY * curveMultiplier;
        float finalRecX = baseRecX * curveMultiplier;

        _targetRotation += new Vector3(finalRecY, finalRecX, 0);
        _shotsFiredInBurst++; 
    }

    public Vector2 CalculateRecoilDelta()
    {
        _targetRotation = Vector3.Lerp(_targetRotation, Vector3.zero, returnSpeed * Time.deltaTime);
        
        Vector3 nextRotation = Vector3.Slerp(_currentRotation, _targetRotation, snappiness * Time.deltaTime);
        
        Vector3 difference = nextRotation - _currentRotation;
        _currentRotation = nextRotation;

        return new Vector2(difference.y, difference.x); 
    }
}