using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

namespace JUTPS.FX
{
    [AddComponentMenu("JU TPS/FX/Blood Screen")]
    [RequireComponent(typeof(Image))]
    public class BloodScreen : MonoBehaviour
    {
        public static BloodScreen instance;
        JUTPS.CharacterBrain.JUCharacterBrain pl;
        Image img;
        float healthvalue;
        Color currentColor;

        void Start()
        {
            img = GetComponent<Image>();
            instance = this;
            FindLocalPlayer();
        }

        void FindLocalPlayer()
        {
            GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
            foreach (GameObject p in players)
            {
                PhotonView pv = p.GetComponent<PhotonView>();
                if (pv != null && pv.IsMine)
                {
                    pl = p.GetComponent<JUTPS.CharacterBrain.JUCharacterBrain>();
                    break;
                }
            }
        }

        void Update()
        {
            if (pl == null)
            {
                FindLocalPlayer();
                return;
            }

            if (pl.CharacterHealth != null)
            {
                healthvalue = Mathf.Lerp(healthvalue, pl.CharacterHealth.Health / pl.CharacterHealth.MaxHealth, 15 * Time.deltaTime);
                currentColor = Color.Lerp(Color.white, Color.clear, healthvalue);
                img.color = Color.Lerp(img.color, currentColor, 5 * Time.deltaTime);
            }
        }

        private void PlayerHasHited()
        {
            img.color = Color.white;
        }

        public static void PlayerTakingDamaged()
        {
            if (instance == null) { return; }
            instance.PlayerHasHited();
        }
    }
}