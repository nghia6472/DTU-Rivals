using UnityEngine;
using System.Collections.Generic;
using Photon.Pun;

public class InventoryController : MonoBehaviourPun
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

        if (loadoutWeapons[0] != null) EquipLocal(0);
        else if (loadoutWeapons[1] != null) EquipLocal(1);
        else EquipLocal(2);
    }

    private int GetSlotIndex(WeaponController.WeaponCategory category)
    {
        if (category == WeaponController.WeaponCategory.Primary) return 0;
        if (category == WeaponController.WeaponCategory.Pistol) return 1;
        return 2;
    }

    private void UnlockWeaponSilently(string wName)
    {
        foreach (var w in allWeapons)
        {
            if (w.weaponName == wName)
            {
                int slot = GetSlotIndex(w.category);
                loadoutWeapons[slot] = w;
                return;
            }
        }
    }

    public void EquipLocal(int index)
    {
        if (loadoutWeapons.Count < 3 || index < 0 || index >= loadoutWeapons.Count || loadoutWeapons[index] == null) return;
        
        if (equippedWeapon != null) equippedWeapon.gameObject.SetActive(false);

        equippedIndex = index;
        equippedWeapon = loadoutWeapons[equippedIndex];
        
        if (equippedWeapon != null) equippedWeapon.gameObject.SetActive(true);
    }

    public void EquipByLoadoutIndex(int index)
    {
        if (loadoutWeapons.Count < 3 || index < 0 || index >= loadoutWeapons.Count || loadoutWeapons[index] == null) return;

        if (photonView.IsMine)
        {
            photonView.RPC("RPC_SyncWeaponEquip", RpcTarget.AllBuffered, index);
        }
    }

    [PunRPC]
    private void RPC_SyncWeaponEquip(int index)
    {
        EquipLocal(index);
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
                int slot = GetSlotIndex(newWeapon.category);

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

    public void RemoveWeaponByCategory(WeaponController.WeaponCategory category)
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