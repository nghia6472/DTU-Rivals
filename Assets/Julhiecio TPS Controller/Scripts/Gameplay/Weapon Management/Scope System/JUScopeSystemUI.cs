using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

namespace JUTPS.WeaponSystem
{
    public class JUScopeSystemUI : MonoBehaviour
    {
        public Image ScopeImage;
        public JUCharacterController PlayerCharacter;
        public bool IsShowingScope { get; private set; }

        private void Start()
        {
            foreach (var controller in FindObjectsByType<JUCharacterController>(FindObjectsSortMode.None))
            {
                if (controller.GetComponent<PhotonView>() != null && controller.GetComponent<PhotonView>().IsMine)
                {
                    PlayerCharacter = controller;
                    break;
                }
            }
        }

        private void Update()
        {
            IsShowingScope = false;

            if (PlayerCharacter != null && PlayerCharacter.HoldableItemInUseRightHand != null)
            {
                if (PlayerCharacter.HoldableItemInUseRightHand is Weapon weapon)
                {
                    if (PlayerCharacter.IsAiming && weapon.AimMode == Weapon.WeaponAimMode.Scope)
                    {
                        IsShowingScope = true;
                        if (weapon.ScopeTexture)
                            ScopeImage.sprite = weapon.ScopeTexture;
                    }
                }
            }

            if (ScopeImage.gameObject.activeSelf != IsShowingScope)
            {
                ScopeImage.gameObject.SetActive(IsShowingScope);
            }
        }
    }
}