using UnityEngine;
using UnityEngine.InputSystem;

public class ShopManager : MonoBehaviour
{
    [Header("Shop UI")]
    public GameObject weaponShopPanel;

    [Header("Game Manager Reference")]
    public GameManager gameManager;

    public bool isShopOpen { get; private set; } = false;

    private void Start()
    {
        if (weaponShopPanel != null)
            weaponShopPanel.SetActive(false);
    }

    private void Update()
    {
        if (gameManager != null && gameManager.CanOpenShop())
        {
            if (Keyboard.current.bKey.wasPressedThisFrame)
            {
                ToggleShop();
            }
        }
    }

    public void ToggleShop()
    {
        if (weaponShopPanel == null) return;

        isShopOpen = !isShopOpen;
        weaponShopPanel.SetActive(isShopOpen);

        if (CursorController.Instance != null)
        {
            CursorController.Instance.SetCursorState(!isShopOpen);
        }
    }

    public void BuyWeapon(string weaponName)
    {
        Debug.Log("Shop: Đang mua súng " + weaponName);

        InventoryController[] allPlayers = FindObjectsOfType<InventoryController>();
        foreach (InventoryController player in allPlayers)
        {
            if (player.GetComponent<Photon.Pun.PhotonView>().IsMine)
            {
                player.EquipByName(weaponName);

                ThirdPersonShooterController shooter = player.GetComponent<ThirdPersonShooterController>();
                if (shooter != null)
                {
                    shooter.UpdateAmmoUI(player.GetCurrentWeapon());
                }

                Debug.Log("Shop: Trang bị " + weaponName + " thành công!");
                break;
            }
        }
        
        CloseShop();
    }

    public void CloseShop() 
    {
        if (weaponShopPanel == null || !isShopOpen) return;
        
        isShopOpen = false;
        weaponShopPanel.SetActive(false);
        
        if (CursorController.Instance != null)
        {
            CursorController.Instance.SetCursorState(true);
        }
    }
}