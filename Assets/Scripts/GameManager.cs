using UnityEngine;
using Photon.Pun;

public class GameManager : MonoBehaviourPunCallbacks
{
    [Header("Player Prefab")]
    [SerializeField] GameObject playerPrefab;

    [Header("Spawn Points")]
    [Tooltip("GameObject position spawn Team A")]
    [SerializeField] Transform spawnPointA;
    
    [Tooltip("GameObject position spawn Team B")]
    [SerializeField] Transform spawnPointB;

    void Start()
    {
        SpawnPlayer();
    }

    void SpawnPlayer()
    {
        if (PhotonNetwork.IsConnectedAndReady)
        {
            Vector3 targetSpawnPos = spawnPointA.position;

            if (PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Team"))
            {
                string myTeam = (string)PhotonNetwork.LocalPlayer.CustomProperties["Team"];
                
                if (myTeam == "TeamA") 
                    targetSpawnPos = spawnPointA.position;
                else if (myTeam == "TeamB") 
                    targetSpawnPos = spawnPointB.position;
            }

            PhotonNetwork.Instantiate(playerPrefab.name, targetSpawnPos, Quaternion.identity);
        }
        else
        {
            Debug.LogError("Chưa kết nối Photon, không thể Spawn!");
        }
    }
}