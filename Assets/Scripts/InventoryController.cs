using UnityEngine;
using System.Collections.Generic;

public class InventoryController : MonoBehaviour
{
    private WeaponController[] allWeapons;
    
    [Header("Current Loadout")]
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

        loadoutWeapons.Clear();

        UnlockWeaponSilently(defaultPistol);
        UnlockWeaponSilently(defaultMelee);

        EquipByLoadoutIndex(0);
    }

    private void UnlockWeaponSilently(string wName)
    {
        foreach (var w in allWeapons)
        {
            if (w.weaponName == wName)
            {
                loadoutWeapons.Add(w);
                return;
            }
        }
    }

    public void EquipByLoadoutIndex(int index)
    {
        if (loadoutWeapons.Count == 0) return;
        if (index < 0 || index >= loadoutWeapons.Count) return;
        if (equippedWeapon != null)
            equippedWeapon.gameObject.SetActive(false);

        equippedIndex = index;
        equippedWeapon = loadoutWeapons[equippedIndex];
        equippedWeapon.gameObject.SetActive(true);
    }

    public void EquipNext()
    {
        if (loadoutWeapons.Count <= 1) return;
        int newIndex = equippedIndex + 1;
        if (newIndex >= loadoutWeapons.Count) newIndex = 0;
        EquipByLoadoutIndex(newIndex);
    }

    public void EquipPrevious()
    {
        if (loadoutWeapons.Count <= 1) return;
        int newIndex = equippedIndex - 1;
        if (newIndex < 0) newIndex = loadoutWeapons.Count - 1;
        EquipByLoadoutIndex(newIndex);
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

                int oldWeaponIndex = loadoutWeapons.FindIndex(x => x.category == newWeapon.category);
                
                if (oldWeaponIndex != -1)
                {
                    loadoutWeapons[oldWeaponIndex].gameObject.SetActive(false);
                    loadoutWeapons.RemoveAt(oldWeaponIndex);
                }

                loadoutWeapons.Add(newWeapon);

                int newIndex = loadoutWeapons.IndexOf(newWeapon);
                EquipByLoadoutIndex(newIndex);
                return;
            }
        }
        
        Debug.LogWarning("Không tìm thấy súng: " + targetWeaponName);
    }
}