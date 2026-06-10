using UnityEngine;
using System.Collections.Generic;

public class InventoryController : MonoBehaviour
{
    private WeaponController[] allWeapons;
    
    [Header("Current Loadout (0:Primary, 1:Secondary, 2:Melee)")]
    public List<WeaponController> loadoutWeapons = new List<WeaponController>();
    
    private WeaponController equippedWeapon;
    private int equippedIndex = -1;

    public void Init(string defaultPistol = "Anubis", string defaultMelee = "Hands")
    {
        allWeapons = GetComponentsInChildren<WeaponController>(true);

        foreach (var weapon in allWeapons)
        {
            weapon.gameObject.SetActive(false);
        }

        if (loadoutWeapons.Count < 3)
        {
            loadoutWeapons.Clear();
            loadoutWeapons.Add(null);
            loadoutWeapons.Add(null);
            loadoutWeapons.Add(null);
        }

        UnlockWeaponSilently(defaultMelee);
       
        if (loadoutWeapons[1] == null)
        {
            UnlockWeaponSilently(defaultPistol);
        }

        if (loadoutWeapons[0] != null)
        {
            EquipByLoadoutIndex(0);
        }
        else if (loadoutWeapons[1] != null)
        {
            EquipByLoadoutIndex(1);
        }
        else
        {
            EquipByLoadoutIndex(2);
        }
    }

    private int GetSlotIndex(string category)
    {
        if (category == "Primary" || category == "Rifle") return 0;
        if (category == "Secondary" || category == "Pistol") return 1;
        return 2;
    }

    private void UnlockWeaponSilently(string wName)
    {
        foreach (var w in allWeapons)
        {
            if (w.weaponName == wName)
            {
                int slot = GetSlotIndex(w.category.ToString());
                loadoutWeapons[slot] = w;
                return;
            }
        }
    }

    public void EquipByLoadoutIndex(int index)
    {
        if (loadoutWeapons.Count < 3) return;
        if (index < 0 || index >= loadoutWeapons.Count) return;
        if (loadoutWeapons[index] == null) return;
        
        if (equippedWeapon != null)
            equippedWeapon.gameObject.SetActive(false);

        equippedIndex = index;
        equippedWeapon = loadoutWeapons[equippedIndex];
        equippedWeapon.gameObject.SetActive(true);
    }

    public void EquipNext()
    {
        if (loadoutWeapons.Count < 3) return;
        int newIndex = equippedIndex;
        for (int i = 0; i < 3; i++)
        {
            newIndex++;
            if (newIndex > 2) newIndex = 0;
            if (loadoutWeapons[newIndex] != null)
            {
                EquipByLoadoutIndex(newIndex);
                return;
            }
        }
    }

    public void EquipPrevious()
    {
        if (loadoutWeapons.Count < 3) return;
        int newIndex = equippedIndex;
        for (int i = 0; i < 3; i++)
        {
            newIndex--;
            if (newIndex < 0) newIndex = 2;
            if (loadoutWeapons[newIndex] != null)
            {
                EquipByLoadoutIndex(newIndex);
                return;
            }
        }
    }

    public WeaponController GetCurrentWeapon()
    {
        return equippedWeapon;
    }

    public void BuyAndEquip(string targetWeaponName)
    {
        if (allWeapons == null || allWeapons.Length == 0) return;

        for (int i = 0; i < allWeapons.Length; i++)
        {
            if (allWeapons[i].weaponName == targetWeaponName)
            {
                WeaponController newWeapon = allWeapons[i];
                int slot = GetSlotIndex(newWeapon.category.ToString());

                while (loadoutWeapons.Count <= slot)
                {
                    loadoutWeapons.Add(null);
                }

                if (loadoutWeapons[slot] != null)
                {
                    loadoutWeapons[slot].gameObject.SetActive(false);
                }

                loadoutWeapons[slot] = newWeapon;
                EquipByLoadoutIndex(slot);
                return;
            }
        }
    }

    public void RemoveWeaponByCategory(string category)
    {
        int slot = GetSlotIndex(category);
        
        if (slot != -1 && slot < loadoutWeapons.Count && loadoutWeapons[slot] != null)
        {
            loadoutWeapons[slot].gameObject.SetActive(false);
            loadoutWeapons[slot] = null;

            if (equippedIndex == slot)
            {
                equippedWeapon = null;
                if (loadoutWeapons[1] != null) EquipByLoadoutIndex(1);
                else EquipByLoadoutIndex(2);
            }
        }
    }

    public WeaponController GetWeaponByName(string targetWeaponName)
    {
        if (allWeapons == null) allWeapons = GetComponentsInChildren<WeaponController>(true);
        
        foreach (var w in allWeapons)
        {
            if (w.weaponName == targetWeaponName) return w;
        }
        return null;
    }
}