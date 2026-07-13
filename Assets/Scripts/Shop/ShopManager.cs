using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using Photon.Pun;
using System.Collections.Generic;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using JUTPS; 
using JUTPS.WeaponSystem;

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

    private Dictionary<string, string> weaponCategoryDictionary = new Dictionary<string, string>()
    {
        { "Anubis", "Pistol" },
        { "Ceasar", "Primary" },
        { "Mustang", "Primary" },
        { "Solar", "Primary" },
        { "Inferno", "Primary" },
        { "Demon", "Primary" },
        { "Hands", "Melee" }
    };

    private List<string> weaponsBoughtThisRound = new List<string>();
    private bool wasPrepPhase = false;
    
    private int currentArmorPricePaid = 0; 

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
            currentArmorPricePaid = 0;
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

    private GameObject GetLocalPlayer()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        foreach (GameObject p in players)
        {
            PhotonView pv = p.GetComponent<PhotonView>();
            if (pv != null && pv.IsMine) return p;
        }
        return null;
    }

    public void BuyWeapon(string weaponData)
    {
        string[] data = weaponData.Split(',');
        if (data.Length < 2) return;

        string weaponName = data[0];
        int price = int.Parse(data[1]);

        GameObject localPlayer = GetLocalPlayer();
        if (localPlayer == null) return;

        string targetCategory = weaponCategoryDictionary.ContainsKey(weaponName) ? weaponCategoryDictionary[weaponName] : "Primary";
        int refundAmount = 0;
        string oldWeaponToDisable = "";

        Weapon[] allWeapons = localPlayer.GetComponentsInChildren<Weapon>(true);
        foreach (Weapon w in allWeapons)
        {
            string wName = w.gameObject.name.Replace("(Clone)", "").Trim();

            if (weaponCategoryDictionary.ContainsKey(wName) && weaponCategoryDictionary[wName] == targetCategory)
            {
                if (w.gameObject.activeInHierarchy)
                {
                    if (wName == weaponName) return;

                    if (weaponsBoughtThisRound.Contains(wName) && weaponPriceDictionary.ContainsKey(wName))
                    {
                        refundAmount = weaponPriceDictionary[wName];
                        weaponsBoughtThisRound.Remove(wName);
                    }
                    oldWeaponToDisable = wName;
                }
            }
        }

        int actualCost = price - refundAmount;

        if (currentMoney >= actualCost)
        {
            SubtractMoney(actualCost);
            
            weaponPriceDictionary[weaponName] = price;
            weaponsBoughtThisRound.Add(weaponName);

            EquipWeaponInJU(localPlayer, oldWeaponToDisable, weaponName);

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

        GameObject localPlayer = GetLocalPlayer();
        if (localPlayer == null) return;

        JUHealth health = localPlayer.GetComponent<JUHealth>();
        if (health == null) return;

        if (health.Armor >= targetArmorAmount) 
        {
            return;
        }

        int refundAmount = currentArmorPricePaid;
        int actualCost = targetPrice - refundAmount;

        if (currentMoney >= actualCost)
        {
            SubtractMoney(actualCost);
            health.UpdateArmorThroughNetwork(targetArmorAmount);
            currentArmorPricePaid = targetPrice;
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

        JUTPS.CameraSystems.JUCameraController.LockMouse(!isShopOpen, !isShopOpen);

        if (isShopOpen)
        {
            MatchUIManager.Instance?.HideJUTPSUI();
        }
        else
        {
            MatchUIManager.Instance?.ShowJUTPSUI();
        }
    }

    public void CloseShop()
    {
        if (weaponShopPanel == null || !isShopOpen) return;

        isShopOpen = false;
        weaponShopPanel.SetActive(false);

        JUTPS.CameraSystems.JUCameraController.LockMouse(true, true);
        
        MatchUIManager.Instance?.ShowJUTPSUI();
    }

    public void SellPistol()
    {
        SellWeaponByCategory("Pistol", "Anubis");
    }

    public void SellWeapon(string category)
    {
        SellWeaponByCategory(category, "");
    }

    private void SellWeaponByCategory(string category, string fallbackWeapon)
    {
        GameObject localPlayer = GetLocalPlayer();
        if (localPlayer == null) return;

        Weapon[] allWeapons = localPlayer.GetComponentsInChildren<Weapon>(true);
        string weaponToSell = "";

        foreach (Weapon w in allWeapons)
        {
            string wName = w.gameObject.name.Replace("(Clone)", "").Trim();

            if (weaponCategoryDictionary.ContainsKey(wName) && weaponCategoryDictionary[wName] == category)
            {
                if (w.gameObject.activeInHierarchy && wName != fallbackWeapon)
                {
                    weaponToSell = wName;
                    break;
                }
            }
        }

        if (!string.IsNullOrEmpty(weaponToSell) && weaponsBoughtThisRound.Contains(weaponToSell))
        {
            int price = weaponPriceDictionary.ContainsKey(weaponToSell) ? weaponPriceDictionary[weaponToSell] : 0;
            if (price > 0)
            {
                SubtractMoney(-price);
                weaponsBoughtThisRound.Remove(weaponToSell);
                
                EquipWeaponInJU(localPlayer, weaponToSell, fallbackWeapon);
            }
        }
    }

    public void SellArmor(string armorData)
    {
        GameObject localPlayer = GetLocalPlayer();
        if (localPlayer == null) return;

        JUHealth health = localPlayer.GetComponent<JUHealth>();
        
        if (health != null && currentArmorPricePaid > 0)
        {
            SubtractMoney(-currentArmorPricePaid); 
            health.UpdateArmorThroughNetwork(0f);
            currentArmorPricePaid = 0; 
        }
    }

    private void EquipWeaponInJU(GameObject player, string weaponToDisable, string weaponToEnable)
    {
        Weapon[] allWeapons = player.GetComponentsInChildren<Weapon>(true);
        
        if (!string.IsNullOrEmpty(weaponToDisable))
        {
            foreach (Weapon w in allWeapons)
            {
                string wName = w.gameObject.name.Replace("(Clone)", "").Trim();
                if (wName == weaponToDisable)
                {
                    w.gameObject.SetActive(false);
                    break;
                }
            }
        }

        if (!string.IsNullOrEmpty(weaponToEnable))
        {
            foreach (Weapon w in allWeapons)
            {
                string wName = w.gameObject.name.Replace("(Clone)", "").Trim();
                if (wName == weaponToEnable)
                {
                    w.gameObject.SetActive(true);
                    break;
                }
            }
        }
    }
}