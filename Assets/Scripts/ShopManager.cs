using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using Photon.Pun;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class ShopManager : MonoBehaviour
{
    [Header("Shop UI")]
    public GameObject weaponShopPanel;
    public TMP_Text moneyText;

    [Header("References")]
    public GameManager gameManager;

    public bool isShopOpen { get; private set; } = false;
    private int currentMoney = 0;

    private void Update()
    {
        if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Cash"))
        {
            currentMoney = (int)PhotonNetwork.LocalPlayer.CustomProperties["Cash"];
            if (moneyText != null) moneyText.text = "$" + currentMoney.ToString();
        }

        if (gameManager != null && gameManager.CanOpenShop())
        {
            if (Keyboard.current.bKey.wasPressedThisFrame)
            {
                ToggleShop();
            }
        }
    }

    public void BuyWeapon(string weaponData)
    {
        string[] data = weaponData.Split(',');
        
        if (data.Length < 2) 
        {
            Debug.LogError("Dữ liệu súng truyền vào bị sai định dạng.");
            return;
        }

        string weaponName = data[0];
        int price = int.Parse(data[1]);

        if (currentMoney >= price)
        {
            SubtractMoney(price);
            
            InventoryController[] allPlayers = FindObjectsOfType<InventoryController>();
            foreach (InventoryController player in allPlayers)
            {
                if (player.GetComponent<PhotonView>().IsMine)
                {
                    player.BuyAndEquip(weaponName);
                    
                    ThirdPersonShooterController shooter = player.GetComponent<ThirdPersonShooterController>();
                    if (shooter != null) shooter.UpdateAmmoUI(player.GetCurrentWeapon());
                    break;
                }
            }
            Debug.Log("Đã mua " + weaponName + " với giá $" + price);
        }
        else
        {
            Debug.Log("Không đủ tiền mua " + weaponName);
        }
    }

    public void BuyArmor(string armorData)
    {
        string[] data = armorData.Split(',');

        if (data.Length < 2) return;

        int armorAmount = int.Parse(data[0]);
        int price = int.Parse(data[1]);

        if (currentMoney >= price)
        {
            SubtractMoney(price);

            PlayerHealth[] allPlayers = FindObjectsOfType<PlayerHealth>();
            foreach (PlayerHealth player in allPlayers)
            {
                if (player.GetComponent<PhotonView>().IsMine)
                {
                    player.BuyArmor(armorAmount);
                    break;
                }
            }
        }
    }

    private void SubtractMoney(int amount)
    {
        int newBalance = currentMoney - amount;
        Hashtable hash = new Hashtable();
        hash.Add("Cash", newBalance);
        PhotonNetwork.LocalPlayer.SetCustomProperties(hash);
    }

    public void ToggleShop()
    {
        isShopOpen = !isShopOpen;
        weaponShopPanel.SetActive(isShopOpen);
        if (CursorController.Instance != null) CursorController.Instance.SetCursorState(!isShopOpen);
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