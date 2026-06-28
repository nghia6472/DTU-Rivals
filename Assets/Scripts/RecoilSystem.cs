using UnityEngine;

public class RecoilSystem : MonoBehaviour
{
    [Header("Recoil Pattern")]
    public AnimationCurve recoilCurve;

    private Vector3 _currentRotation;
    private Vector3 _targetRotation;
    
    private int _shotsFiredInBurst = 0;
    private float _timeSinceLastShot = 0f;

    private float _currentReturnSpeed = 2f;
    private float _currentSnappiness = 20f;
    private float _currentCooldown = 0.3f;

    private void Update()
    {
        _timeSinceLastShot += Time.deltaTime;

        if (_timeSinceLastShot > _currentCooldown && _shotsFiredInBurst > 0)
        {
            _shotsFiredInBurst = 0;
        }
    }

    public void GenerateRecoil(bool isAiming, WeaponController weapon)
    {
        if (weapon == null) return;

        _timeSinceLastShot = 0f;
        _currentReturnSpeed = weapon.returnSpeed;
        _currentSnappiness = weapon.snappiness;
        _currentCooldown = weapon.resetCooldown;

        Vector2 vertRecoil = isAiming ? weapon.adsVerticalRecoil : weapon.hipfireVerticalRecoil;
        Vector2 horzRecoil = isAiming ? weapon.adsHorizontalRecoil : weapon.hipfireHorizontalRecoil;

        float baseRecY = Random.Range(vertRecoil.x, vertRecoil.y);
        float baseRecX = Random.Range(horzRecoil.x, horzRecoil.y);

        float currentShotMarker = Mathf.Min(_shotsFiredInBurst, 30f);
        
        float curveMultiplier = 1f;
        if (recoilCurve != null && recoilCurve.keys.Length > 0)
        {
            curveMultiplier = recoilCurve.Evaluate(currentShotMarker);
        }

        float finalRecY = baseRecY * curveMultiplier;
        float finalRecX = baseRecX * curveMultiplier;

        _targetRotation += new Vector3(finalRecY, finalRecX, 0);
        _shotsFiredInBurst++; 
    }

    public Vector2 CalculateRecoilDelta()
    {
        _targetRotation = Vector3.Lerp(_targetRotation, Vector3.zero, _currentReturnSpeed * Time.deltaTime);
        Vector3 nextRotation = Vector3.Slerp(_currentRotation, _targetRotation, _currentSnappiness * Time.deltaTime);
        Vector3 difference = nextRotation - _currentRotation;
        _currentRotation = nextRotation;

        return new Vector2(difference.y, difference.x); 
    }
}