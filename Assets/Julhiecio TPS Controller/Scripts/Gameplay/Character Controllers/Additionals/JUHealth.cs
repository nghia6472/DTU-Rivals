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
            CheckHealthState();

            if (hitPosition != Vector3.zero && BloodHitParticle != null)
            {
                GameObject fxParticle = Instantiate(BloodHitParticle, hitPosition, Quaternion.identity);
                fxParticle.hideFlags = HideFlags.HideInHierarchy;
                Destroy(fxParticle, 3);
            }

            if (BloodScreenEffect)
            {
                if (photonView == null || photonView.IsMine)
                {
                    try 
                    { 
                        BloodScreen.PlayerTakingDamaged(); 
                    } 
                    catch { }
                }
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

                Rigidbody rb = GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.useGravity = false;
                    rb.isKinematic = true;
                }

                CapsuleCollider col = GetComponent<CapsuleCollider>();
                if (col != null) col.enabled = false;

                Animator anim = GetComponent<Animator>();
                if (anim != null)
                {
                    anim.SetBool("Dying", true);
                }

                try 
                { 
                    OnDeath?.Invoke(); 
                } 
                catch { }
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