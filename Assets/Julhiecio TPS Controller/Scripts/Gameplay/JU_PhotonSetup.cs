using UnityEngine;
using Photon.Pun;
using JUTPS;

[RequireComponent(typeof(PhotonView))]
public class JU_PhotonSetup : MonoBehaviourPun
{
    private JUCharacterController juController;

    void Start()
    {
        juController = GetComponent<JUCharacterController>();

        if (!photonView.IsMine)
        {
            juController.UseDefaultControllerInput = false;

            var thirdPersonCamera = GetComponentInChildren<JUTPS.CameraSystems.JUCameraController>();
            if (thirdPersonCamera != null)
            {
                thirdPersonCamera.gameObject.SetActive(false);
            }

            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true; 
        }
        else
        {
            juController.UseDefaultControllerInput = true;
        }
    }
}