using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using Photon.Pun;
using System.Collections.Generic;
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

    private Dictionary<string, int> weaponPriceDictionary = new Dictionary<string, int>()
    {
        { "Anubis", 0 },
        { "Ceasar", 500 },
        { "Mustang", 800 },
        { "Solar", 2000 },
        { "Inferno", 2900 },
        { "Demon", 3500 },
        { "Hands", 0 }
    };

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

        InventoryController localPlayer = null;
        InventoryController[] allPlayers = FindObjectsByType<InventoryController>(FindObjectsSortMode.None);
        foreach (InventoryController player in allPlayers)
        {
            if (player.GetComponent<PhotonView>().IsMine)
            {
                localPlayer = player;
                break;
            }
        }

        if (localPlayer == null) return;

        WeaponController targetWeapon = null;
        foreach (WeaponController w in localPlayer.GetComponentsInChildren<WeaponController>(true))
        {
            if (w.weaponName == weaponName)
            {
                targetWeapon = w;
                break;
            }
        }

        if (targetWeapon == null) return;

        int refundAmount = 0;
        
        WeaponController oldWeapon = localPlayer.loadoutWeapons.Find(x => x != null && x.category.ToString() == targetWeapon.category.ToString());

        if (oldWeapon != null)
        {
            if (oldWeapon.weaponName == weaponName)
            {
                Debug.Log("Bạn đã sở hữu khẩu này rồi!");
                return;
            }

            if (weaponPriceDictionary.ContainsKey(oldWeapon.weaponName))
            {
                refundAmount = weaponPriceDictionary[oldWeapon.weaponName];
            }
        }

        int actualCost = price - refundAmount;

        if (currentMoney >= actualCost)
        {
            SubtractMoney(actualCost);
            
            weaponPriceDictionary[weaponName] = price;

            localPlayer.BuyAndEquip(weaponName);
            
            ThirdPersonShooterController shooter = localPlayer.GetComponent<ThirdPersonShooterController>();
            if (shooter != null) shooter.UpdateAmmoUI(localPlayer.GetCurrentWeapon());

            CloseShop();
        }
        else
        {
            Debug.Log($"[SHOP] Từ chối giao dịch: Cần ${actualCost} nhưng chỉ có ${currentMoney}");
            
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void BuyArmor(string armorData)
    {
        string[] data = armorData.Split(',');

        if (data.Length < 2) return;

        int targetArmorAmount = int.Parse(data[0]);
        int targetPrice = int.Parse(data[1]);

        PlayerHealth localPlayer = PlayerHealth.LocalPlayerInstance;
        if (localPlayer == null) return;

        if (localPlayer.currentArmor == targetArmorAmount) 
        {
            Debug.Log("Bạn đã trang bị loại giáp này rồi!");
            return;
        }

        int refundAmount = localPlayer.currentArmorPrice;
        int actualCost = targetPrice - refundAmount;

        if (currentMoney >= actualCost)
        {
            SubtractMoney(actualCost);
            localPlayer.SetArmor(targetArmorAmount, targetPrice);

            if (actualCost > 0)
                Debug.Log($"Đã nâng cấp lên giáp to. Bù thêm ${actualCost}");
            else if (actualCost < 0)
                Debug.Log($"Đã hạ cấp xuống giáp nhỏ. Nhận lại ${-actualCost}");
        }
        else
        {
            Debug.Log($"Không đủ tiền! Cần bù thêm ${actualCost}");
        }
    }

    private void SubtractMoney(int amount)
    {
        int newBalance = currentMoney - amount;
        
        if (newBalance > 9000) newBalance = 9000; 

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

    public void SellPistol()
    {
        InventoryController localPlayer = null;
        foreach (InventoryController player in FindObjectsByType<InventoryController>(FindObjectsSortMode.None))
        {
            if (player.GetComponent<PhotonView>().IsMine)
            {
                localPlayer = player;
                break;
            }
        }

        if (localPlayer == null) return;

        WeaponController currentPistol = localPlayer.loadoutWeapons.Find(x => x != null && x.category.ToString() == "Pistol");

        if (currentPistol != null && currentPistol.weaponName != "Anubis")
        {
            int price = weaponPriceDictionary.ContainsKey(currentPistol.weaponName) ? weaponPriceDictionary[currentPistol.weaponName] : 0;
            
            if (price > 0)
            {
                SubtractMoney(-price);
                
                localPlayer.BuyAndEquip("Anubis");

                ThirdPersonShooterController shooter = localPlayer.GetComponent<ThirdPersonShooterController>();
                if (shooter != null) shooter.UpdateAmmoUI(localPlayer.GetCurrentWeapon());

                Debug.Log($"Đã bán {currentPistol.weaponName} và nhận lại ${price}");
            }
        }
        else
        {
            Debug.Log("Không thể bán súng lục mặc định!");
        }
    }

    public void SellWeapon(string category)
    {
        InventoryController localPlayer = null;
        foreach (InventoryController player in FindObjectsByType<InventoryController>(FindObjectsSortMode.None))
        {
            if (player.GetComponent<PhotonView>().IsMine)
            {
                localPlayer = player;
                break;
            }
        }

        if (localPlayer == null) return;

        WeaponController weaponToSell = localPlayer.loadoutWeapons.Find(x => x != null && x.category.ToString() == category);

        if (weaponToSell != null)
        {
            int price = weaponPriceDictionary.ContainsKey(weaponToSell.weaponName) ? weaponPriceDictionary[weaponToSell.weaponName] : 0;
            
            if (price > 0)
            {
                SubtractMoney(-price);
                localPlayer.RemoveWeaponByCategory(category);

                ThirdPersonShooterController shooter = localPlayer.GetComponent<ThirdPersonShooterController>();
                if (shooter != null) shooter.UpdateAmmoUI(localPlayer.GetCurrentWeapon());

                Debug.Log($"Đã bán {weaponToSell.weaponName} và nhận lại ${price}");
            }
            else
            {
                Debug.Log("Không thể bán vũ khí mặc định!");
            }
        }
        else
        {
            Debug.Log($"Bạn không có súng loại {category} để bán!");
        }
    }

    public void SellArmor(string armorData)
    {
        string[] data = armorData.Split(',');

        if (data.Length < 2) return;

        int armorAmount = int.Parse(data[0]);
        int price = int.Parse(data[1]);

        PlayerHealth localPlayer = PlayerHealth.LocalPlayerInstance;

        if (localPlayer != null)
        {
            if (localPlayer.currentArmor >= armorAmount) 
            {
                SubtractMoney(-price);
                localPlayer.RemoveArmor(armorAmount);
                localPlayer.currentArmorPrice = 0; 
                
                Debug.Log($"Đã bán {armorAmount} giáp, nhận lại ${price}");
            }
            else
            {
                Debug.Log("Bạn không sở hữu loại giáp này để bán!");
            }
        }
    }
}