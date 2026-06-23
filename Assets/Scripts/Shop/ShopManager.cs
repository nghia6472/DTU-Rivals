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

    private List<string> weaponsBoughtThisRound = new List<string>();
    private bool wasPrepPhase = false;

    private void Update()
    {
        if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Cash"))
        {
            currentMoney = (int)PhotonNetwork.LocalPlayer.CustomProperties["Cash"];
            if (moneyText != null) moneyText.text = "$" + currentMoney.ToString();
        }

        bool isPrepPhase = gameManager != null && gameManager.CanOpenShop();

        if (isPrepPhase && !wasPrepPhase)
        {
            weaponsBoughtThisRound.Clear();
            if (PlayerHealth.LocalPlayerInstance != null)
            {
                PlayerHealth.LocalPlayerInstance.currentArmorPrice = 0;
            }
        }
        wasPrepPhase = isPrepPhase;

        if (isPrepPhase)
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
        
        // VÁ LỖI: Sửa cấu trúc tìm kiếm từ ToString() sang so sánh Enum trực tiếp
        WeaponController oldWeapon = localPlayer.loadoutWeapons.Find(x => x != null && x.category == targetWeapon.category);

        if (oldWeapon != null)
        {
            if (oldWeapon.weaponName == weaponName)
            {
                return;
            }

            if (weaponsBoughtThisRound.Contains(oldWeapon.weaponName) && weaponPriceDictionary.ContainsKey(oldWeapon.weaponName))
            {
                refundAmount = weaponPriceDictionary[oldWeapon.weaponName];
                weaponsBoughtThisRound.Remove(oldWeapon.weaponName);
            }
        }

        int actualCost = price - refundAmount;

        if (currentMoney >= actualCost)
        {
            SubtractMoney(actualCost);
            
            weaponPriceDictionary[weaponName] = price;
            weaponsBoughtThisRound.Add(weaponName);

            localPlayer.BuyAndEquip(weaponName);
            
            ThirdPersonShooterController shooter = localPlayer.GetComponent<ThirdPersonShooterController>();
            if (shooter != null) shooter.UpdateAmmoUI(localPlayer.GetCurrentWeapon());

            CloseShop();
        }
        else
        {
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
            return;
        }

        int refundAmount = localPlayer.currentArmorPrice;
        int actualCost = targetPrice - refundAmount;

        if (currentMoney >= actualCost)
        {
            SubtractMoney(actualCost);
            localPlayer.SetArmor(targetArmorAmount, targetPrice);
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

        // VÁ LỖI: Chuyển "Pistol" (string) thành WeaponController.WeaponCategory.Pistol (Enum)
        WeaponController currentPistol = localPlayer.loadoutWeapons.Find(x => x != null && x.category == WeaponController.WeaponCategory.Pistol);

        if (currentPistol != null && currentPistol.weaponName != "Anubis")
        {
            if (weaponsBoughtThisRound.Contains(currentPistol.weaponName))
            {
                int price = weaponPriceDictionary.ContainsKey(currentPistol.weaponName) ? weaponPriceDictionary[currentPistol.weaponName] : 0;
                
                if (price > 0)
                {
                    SubtractMoney(-price);
                    weaponsBoughtThisRound.Remove(currentPistol.weaponName);
                    
                    localPlayer.BuyAndEquip("Anubis");

                    ThirdPersonShooterController shooter = localPlayer.GetComponent<ThirdPersonShooterController>();
                    if (shooter != null) shooter.UpdateAmmoUI(localPlayer.GetCurrentWeapon());
                }
            }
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

        WeaponController.WeaponCategory catEnum;
        if (System.Enum.TryParse(category, out catEnum))
        {
            WeaponController weaponToSell = localPlayer.loadoutWeapons.Find(x => x != null && x.category == catEnum);

            if (weaponToSell != null)
            {
                if (weaponsBoughtThisRound.Contains(weaponToSell.weaponName))
                {
                    int price = weaponPriceDictionary.ContainsKey(weaponToSell.weaponName) ? weaponPriceDictionary[weaponToSell.weaponName] : 0;
                    
                    if (price > 0)
                    {
                        SubtractMoney(-price);
                        weaponsBoughtThisRound.Remove(weaponToSell.weaponName);
                        
                        localPlayer.RemoveWeaponByCategory(catEnum);

                        ThirdPersonShooterController shooter = localPlayer.GetComponent<ThirdPersonShooterController>();
                        if (shooter != null) shooter.UpdateAmmoUI(localPlayer.GetCurrentWeapon());
                    }
                }
            }
        }
    }

    public void SellArmor(string armorData)
    {
        PlayerHealth localPlayer = PlayerHealth.LocalPlayerInstance;

        if (localPlayer != null)
        {
            if (localPlayer.currentArmorPrice > 0) 
            {
                int refundMoney = localPlayer.currentArmorPrice;

                SubtractMoney(-refundMoney); 
                
                localPlayer.RefundArmor(); 
                localPlayer.currentArmorPrice = 0; 
            }
        }
    }
}