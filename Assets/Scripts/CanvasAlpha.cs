using UnityEngine;
using Photon.Pun;
using Unity.Cinemachine; 
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class CanvasAlpha : MonoBehaviourPun
{
    #region FIELDS SERIALIZED

    [Header("References")]
    [Tooltip("Component Canvas Group of UI")]
    [SerializeField]
    private CanvasGroup canvasGroup;

    [Header("Settings")]
    [Tooltip("Interpolation.")]
    [Range(0.0f, 25.0f)]
    [SerializeField]
    private float interpolationSpeed = 12.0f;
    
    [Tooltip("Transparent of opening Cursor")]
    [Range(0.0f, 1.0f)]
    [SerializeField]
    private float cursorUnlockedAlpha = 0.6f;
    
    #endregion
    
    #region METHODS
    
    private void Update()
    {
        if (photonView != null && !photonView.IsMine) return;

        if (canvasGroup == null)
        {
            return;
        }

        bool isCursorLocked = Cursor.lockState == CursorLockMode.Locked;
        float targetAlpha = isCursorLocked ? 1.0f : cursorUnlockedAlpha;
        canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, Time.deltaTime * interpolationSpeed);
    }
    
    #endregion
}