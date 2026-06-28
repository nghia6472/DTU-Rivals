using UnityEngine;
using Photon.Pun;

public class PlayerSetup : MonoBehaviourPun
{
    [Header("Camera & Audio")]
    public GameObject playerCamera; 
    
    public AudioListener audioListener;

    [Header("Scripts cần tắt của người khác")]
    public Behaviour[] componentsToDisable;

    void Start()
    {
        if (!photonView.IsMine)
        {
            if (playerCamera != null) playerCamera.SetActive(false);
            if (audioListener != null) audioListener.enabled = false;

            foreach (Behaviour comp in componentsToDisable)
            {
                if (comp != null)
                {
                    if (comp.GetType() == typeof(ThirdPersonShooterController) || 
                        comp.GetType() == typeof(ScopeController))
                    {
                        continue;
                    }

                    comp.enabled = false;
                }
            }
        }
        else
        {
            if (playerCamera != null) playerCamera.SetActive(true);
            if (audioListener != null) audioListener.enabled = true;
            
        }
    }
}