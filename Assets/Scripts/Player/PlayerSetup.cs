using UnityEngine;
using Photon.Pun;

public class PlayerSetup : MonoBehaviourPun
{
    [Header("Camera Settings")]
    public GameObject localCamera; 

    [Header("JU TPS3 Components To Disable")]
    public Behaviour[] juComponentsToDisable;

    void Start()
    {
        if (!photonView.IsMine)
        {
            if (localCamera != null) localCamera.SetActive(false);

            foreach (Behaviour comp in juComponentsToDisable)
            {
                if (comp != null)
                {
                    comp.enabled = false;
                }
            }

            if (TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                rb.isKinematic = true;
            }
        }
        else
        {
            if (localCamera != null) localCamera.SetActive(true);
        }
    }
}