using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using JUTPS.FX;
using JUTPSEditor.JUHeader;
using Photon.Pun;

namespace JUTPS
{
    [AddComponentMenu("JU TPS/Third Person System/Additionals/JU Health")]
    public class JUHealth : MonoBehaviourPun
    {
        [JUHeader("Settings")]
        public float Health = 100;
        public float MaxHealth = 100;

        [JUHeader("Armor Settings")]
        public float Armor = 0;
        public float MaxArmor = 100;
        [Range(0f, 1f)]
        [Tooltip("Tỉ lệ hấp thụ sát thương của giáp (1 = Giáp gánh 100% sát thương, 0.5 = Giáp gánh 50% sát thương)")]
        public float ArmorAbsorption = 1f;

        [JUHeader("Effects")]
        public bool BloodScreenEffect = false;
        public GameObject BloodHitParticle;

        [JUHeader("On Death Event")]
        public UnityEvent OnDeath;

        [JUHeader("Stats")]
        public bool IsDead;

        void Start()
        {
            LimitHealth();
            InvokeRepeating(nameof(CheckHealthState), 0, 0.5f);
        }

        private void LimitHealth()
        {
            Health = Mathf.Clamp(Health, 0, MaxHealth);
            Armor = Mathf.Clamp(Armor, 0, MaxArmor);
        }

        public static void DoDamage(JUHealth health, float damage, Vector3 hitPosition = default(Vector3))
        {
            health.DoDamage(damage, hitPosition);
        }

        public void DoDamage(float damage, Vector3 hitPosition = default(Vector3))
        {
            if (photonView != null && PhotonNetwork.IsConnected)
            {
                photonView.RPC(nameof(RPC_DoDamage), RpcTarget.All, damage, hitPosition);
            }
            else
            {
                RPC_DoDamage(damage, hitPosition);
            }
        }

        [PunRPC]
        public void RPC_DoDamage(float damage, Vector3 hitPosition)
        {
            if (Armor > 0)
            {
                float damageToArmor = damage * ArmorAbsorption;
                float damageToHealth = damage - damageToArmor;

                if (Armor >= damageToArmor)
                {
                    Armor -= damageToArmor;
                }
                else
                {
                    float remainingDamage = damageToArmor - Armor;
                    Armor = 0;
                    damageToHealth += remainingDamage; 
                }
                
                Health -= damageToHealth;
            }
            else
            {
                Health -= damage;
            }

            LimitHealth();
            Invoke(nameof(CheckHealthState), 0.016f);

            if (BloodScreenEffect)
            {
                if (photonView == null || photonView.IsMine)
                {
                    BloodScreen.PlayerTakingDamaged();
                }
            }

            if (hitPosition != Vector3.zero && BloodHitParticle != null)
            {
                GameObject fxParticle = Instantiate(BloodHitParticle, hitPosition, Quaternion.identity);
                fxParticle.hideFlags = HideFlags.HideInHierarchy;
                Destroy(fxParticle, 3);
            }
        }

        public void CheckHealthState()
        {
            LimitHealth();

            if (Health <= 0 && IsDead == false)
            {
                Health = 0;
                IsDead = true;

                foreach (Damager dmg in GetComponentsInChildren<Damager>()) dmg.gameObject.SetActive(false);

                OnDeath.Invoke();
            }

            if (Health > 0) IsDead = false;
        }

        public void UpdateArmorThroughNetwork(float newArmorValue)
        {
            if (photonView != null && PhotonNetwork.IsConnected)
            {
                photonView.RPC(nameof(RPC_SetArmor), RpcTarget.All, newArmorValue);
            }
            else
            {
                RPC_SetArmor(newArmorValue);
            }
        }

        [PunRPC]
        private void RPC_SetArmor(float newArmorValue)
        {
            Armor = newArmorValue;
            LimitHealth();
        }

        [PunRPC]
        public void RPC_TakeDamage(float damage)
        {
            RPC_DoDamage(damage, Vector3.zero);
        }
    }
}