using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class KillFeedManager : MonoBehaviourPun
{
    public static KillFeedManager Instance;

    [Header("UI References")]
    public GameObject killFeedItemPrefab;
    public Transform killFeedContainer;

    [System.Serializable]
    public struct WeaponIconMapping
    {
        public string weaponName;
        public Sprite weaponSprite;
    }

    [Header("Weapon Database")]
    public WeaponIconMapping[] weaponIcons;

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    public void BroadcastKill(int killerActorNumber, int victimActorNumber, string weaponName)
    {
        photonView.RPC("RPC_ShowKillFeed", RpcTarget.All, killerActorNumber, victimActorNumber, weaponName);
    }

    [PunRPC]
    private void RPC_ShowKillFeed(int killerActorNumber, int victimActorNumber, string weaponName)
    {
        Player killer = PhotonNetwork.CurrentRoom.GetPlayer(killerActorNumber);
        Player victim = PhotonNetwork.CurrentRoom.GetPlayer(victimActorNumber);

        string killerName = killer != null ? killer.NickName : "Unknown";
        string victimName = victim != null ? victim.NickName : "Unknown";

        GameObject go = Instantiate(killFeedItemPrefab, killFeedContainer);
        KillFeedItem item = go.GetComponent<KillFeedItem>();

        Sprite icon = GetWeaponSprite(weaponName);

        item.Setup(killerName, victimName, icon);
    }

    private Sprite GetWeaponSprite(string wName)
    {
        foreach (var w in weaponIcons)
        {
            if (w.weaponName == wName) return w.weaponSprite;
        }
        return null;
    }
}