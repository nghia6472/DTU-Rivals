using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;

public class GameManager : MonoBehaviourPunCallbacks
{
    [Header("Player Prefab")]
    [SerializeField] GameObject playerPrefab;

    [Header("Spawn Points")]
    [Tooltip("GameObject position spawn Team A")]
    [SerializeField] Transform spawnPointA;
    
    [Tooltip("GameObject position spawn Team B")]
    [SerializeField] Transform spawnPointB;

    [Header("UI")]
    [Tooltip("Panel Join Button")]
    [SerializeField] GameObject teamSelectionPanel;

    void Start()
    {
        if (teamSelectionPanel != null)
        {
            teamSelectionPanel.SetActive(true);
        }
    }

    public void OnJoinTeamA()
    {
        SpawnPlayer(spawnPointA.position);
    }

    public void OnJoinTeamB()
    {
        SpawnPlayer(spawnPointB.position);
    }

    void SpawnPlayer(Vector3 spawnPos)
    {
        if (PhotonNetwork.IsConnectedAndReady)
        {
            PhotonNetwork.Instantiate(playerPrefab.name, spawnPos, Quaternion.identity);
            if (teamSelectionPanel != null)
            {
                teamSelectionPanel.SetActive(false);
            }
        }
        else
        {
            Debug.LogError("Chưa kết nối Photon, không thể Spawn!");
        }
    }
}