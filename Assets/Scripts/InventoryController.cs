using UnityEngine;

public class InventoryController : MonoBehaviour
{
    private WeaponController[] weapons;
    
    private WeaponController equippedWeapon;
    private int equippedIndex = -1;

    public void Init(int startIndex = 0)
    {
        weapons = GetComponentsInChildren<WeaponController>(true);

        foreach (var weapon in weapons)
        {
            weapon.gameObject.SetActive(false);
        }
        Equip(startIndex);
    }

    public void Equip(int index)
    {
        if (weapons == null || weapons.Length == 0) return;
        if (index < 0 || index >= weapons.Length) return;

        if (equippedIndex == index) return;

        if (equippedWeapon != null)
            equippedWeapon.gameObject.SetActive(false);

        equippedIndex = index;
        equippedWeapon = weapons[equippedIndex];
        equippedWeapon.gameObject.SetActive(true);
    }

    public void EquipNext()
    {
        int newIndex = equippedIndex + 1;
        if (newIndex >= weapons.Length) newIndex = 0;
        Equip(newIndex);
    }

    public void EquipPrevious()
    {
        int newIndex = equippedIndex - 1;
        if (newIndex < 0) newIndex = weapons.Length - 1;
        Equip(newIndex);
    }

    public WeaponController GetCurrentWeapon()
    {
        return equippedWeapon;
    }
}