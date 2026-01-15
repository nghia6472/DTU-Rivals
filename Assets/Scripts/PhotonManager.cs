using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using Photon.Realtime;
using System.Text.RegularExpressions;

public class PhotonManager : MonoBehaviourPunCallbacks
{
    [Header("Login UI")]
    public TMP_InputField userNameText;

    [Header("Error UI")]
    public GameObject bugPanel;
    public TMP_Text bugText;

    [Header("Room UI")]
    public TMP_InputField roomNameText;
    public TMP_InputField maxPlayer;

    [Header("Panels")]
    public GameObject LoginPanel;
    public GameObject LobbyPanel;
    public GameObject CreateRoomPanel;
    public GameObject LoadingPanel;
    public GameObject RoomListPanel;

    private Dictionary <string, RoomInfo> roomListData;

    public GameObject roomListPrefabs;
    public GameObject roomListParent;

    private Dictionary <string, GameObject> roomListGameobject;
    private Dictionary <int, GameObject> playerListGameobject;


    [Header("Inside Room Panel")]
    public GameObject InsideRoomPanel;
    public GameObject playerListItemPrefab;
    public GameObject playerListItemParent;
    public GameObject PlayButton;

    [Header("Validation Settings")]
    [SerializeField] private int minNameLength = 3;
    [SerializeField] private int maxNameLength = 13;

    #region UnityMethods
    void Start()
    {
        ActivateMyPanel(LoginPanel.name);
        roomListData = new Dictionary<string, RoomInfo>();
        roomListGameobject = new Dictionary<string, GameObject>();
        PhotonNetwork.AutomaticallySyncScene = true;

        if (bugPanel != null) bugPanel.SetActive(false);
        if (userNameText != null) userNameText.characterLimit = maxNameLength;
    }

    void Update()
    {
        //Debug.Log("Network state:" + PhotonNetwork.NetworkClientState);
    }
    
    #endregion

    #region UiMethods
    public void OnLoginClick()
    {
        string name = userNameText.text;

        if (string.IsNullOrEmpty(name))
        {
            ShowError("Vui lòng nhập tên!");
            return;
        }

        if (name.Length < minNameLength)
        {
            ShowError("Tên quá ngắn (Tối thiểu " + minNameLength + " ký tự)!");
            return;
        }

        if (!Regex.IsMatch(name, "^[a-zA-Z0-9_]*$"))
        {
            ShowError("Tên không được chứa ký tự đặc biệt!");
            return;
        }

        HideError();
        PhotonNetwork.LocalPlayer.NickName = name;
        PhotonNetwork.ConnectUsingSettings();
        ActivateMyPanel(LoadingPanel.name);
    }

    private void ShowError(string message)
    {
        if (bugPanel != null)
        {
            bugPanel.SetActive(true);
            if (bugText != null)
            {
                bugText.text = message;
            }
        }
        else
        {
            Debug.LogWarning("Chưa gán Bug Panel! Lỗi là: " + message);
        }
    }

    public void OnCloseBugPanel()
    {
        HideError();
    }

    private void HideError()
    {
        if (bugPanel != null) bugPanel.SetActive(false);
    }

    public void OnClickRoomCreate()
    {
        string roomName = roomNameText.text;
        if (string.IsNullOrEmpty(roomName))
        {
            roomName = roomName + Random.Range(0, 1000);
        }
        RoomOptions roomOptions = new RoomOptions();
        roomOptions.MaxPlayers = (byte)int.Parse(maxPlayer.text);
        PhotonNetwork.CreateRoom(roomName,roomOptions);
    }

    public void OnCancelClick()
    {
        ActivateMyPanel(LobbyPanel.name);
    }

    public void RoomListBtnClicked()
    {
        if (!PhotonNetwork.InLobby)
        {
            PhotonNetwork.JoinLobby();
        }
        ActivateMyPanel(RoomListPanel.name);
    }

    public void BackFromRoomList()
    {
        if(PhotonNetwork.InLobby)
        {
            PhotonNetwork.LeaveLobby();
        }
        ActivateMyPanel(LobbyPanel.name);
    }

    public void BackFromPlayerList()
    {
        if(PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
        ActivateMyPanel(LobbyPanel.name);
    }

    #endregion

    #region PHOTON_CALLBACKS
    public override void OnConnected()
    {
        Debug.Log("Connected to Internet!");
    }

    public override void OnConnectedToMaster()
    {
        Debug.Log(PhotonNetwork.LocalPlayer.NickName + " is connected to photon...");
        ActivateMyPanel(LobbyPanel.name);
    }

    public override void OnCreatedRoom()
    {
        Debug.Log(PhotonNetwork.CurrentRoom.Name + " Created !");
    }

    public override void OnJoinedRoom()
    {
        Debug.Log(PhotonNetwork.LocalPlayer.NickName + "Room Joined !");
        ActivateMyPanel(InsideRoomPanel.name);

        if (playerListGameobject == null)
        {
            playerListGameobject = new Dictionary<int, GameObject>();
        }

        if(PhotonNetwork.IsMasterClient)
        {
            PlayButton.SetActive(true);
        }
        else
        {
            PlayButton.SetActive(false);
        }

        foreach(Player p in PhotonNetwork.PlayerList)
        {
            GameObject playerListItem = Instantiate(playerListItemPrefab);
            playerListItem.transform.SetParent(playerListItemParent.transform);
            playerListItem.transform.localScale = Vector3.one;

            playerListItem.transform.GetChild(0).gameObject.GetComponent<TMP_Text>().text=p.NickName;
            if (p.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
            {
                playerListItem.transform.GetChild(1).gameObject.SetActive(true);
            }
            else
            {
                playerListItem.transform.GetChild(1).gameObject.SetActive(false);
            }

            playerListGameobject.Add(p.ActorNumber, playerListItem);

        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        GameObject playerListItem = Instantiate(playerListItemPrefab);
            playerListItem.transform.SetParent(playerListItemParent.transform);
            playerListItem.transform.localScale = Vector3.one;

            playerListItem.transform.GetChild(0).gameObject.GetComponent<TMP_Text>().text=newPlayer.NickName;
            if (newPlayer.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
            {
                playerListItem.transform.GetChild(1).gameObject.SetActive(true);
            }
            else
            {
                playerListItem.transform.GetChild(1).gameObject.SetActive(false);
            }

            playerListGameobject.Add(newPlayer.ActorNumber, playerListItem);
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Destroy(playerListGameobject[otherPlayer.ActorNumber]);
        playerListGameobject.Remove(otherPlayer.ActorNumber);

        if(PhotonNetwork.IsMasterClient)
        {
            PlayButton.SetActive(true);
        }
        else
        {
            PlayButton.SetActive(false);
        }
    }

    public void OnClickPlayButton()
    {
        if(PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.LoadLevel("Game");
        }
    }

    public override void OnLeftRoom()
    {
        ActivateMyPanel(LobbyPanel.name);
        foreach (GameObject obj in playerListGameobject.Values)
        {
            Destroy(obj);
        }
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        ClearRoomList();

        foreach (RoomInfo rooms in roomList)
        {
            Debug.Log("Room Name :" + rooms.Name);
            if(!rooms.IsOpen || !rooms.IsVisible || rooms.RemovedFromList)
            {
                if(roomListData.ContainsKey(rooms.Name))
                {
                    roomListData.Remove(rooms.Name);
                }
            }
            else{
                if(roomListData.ContainsKey(rooms.Name))
                {
                    roomListData[rooms.Name] = rooms;
                }
                else
                {
                    roomListData.Add(rooms.Name, rooms);
                }
            }
        }

        foreach(RoomInfo roomItem in roomListData.Values)
        {
            GameObject roomListItemObject = Instantiate(roomListPrefabs);
            roomListItemObject.transform.SetParent(roomListParent.transform);
            roomListItemObject.transform.localScale = Vector3.one;

            Debug.Log("Room Name :;" + roomItem.Name);
            roomListItemObject.transform.GetChild(0).gameObject.GetComponent<TMP_Text>().text = roomItem.Name;
            roomListItemObject.transform.GetChild(1).gameObject.GetComponent<TMP_Text>().text = roomItem.PlayerCount + "/" + roomItem.MaxPlayers;
            roomListItemObject.transform.GetChild(2).gameObject.GetComponent<Button>().onClick.AddListener(() => RoomJoinFromList(roomItem.Name));
            roomListGameobject.Add(roomItem.Name, roomListItemObject);  
        }
    }

    public override void OnLeftLobby()
    {
        ClearRoomList();
        roomListData.Clear();
    }

    #endregion

    #region Public_Methods

    public void RoomJoinFromList(string roomName)
    {
        if(PhotonNetwork.InLobby)
        {
            PhotonNetwork.LeaveLobby();
        }
        PhotonNetwork.JoinRoom(roomName);
    }

    public void ClearRoomList()
    {
        if(roomListGameobject.Count > 0)
        {
            foreach(var v in roomListGameobject.Values)
            {
                Destroy(v);
            }
            roomListGameobject.Clear();
        }
    }

    public void ActivateMyPanel(string panelName)
    {
        LobbyPanel.SetActive(panelName.Equals(LobbyPanel.name));
        LoginPanel.SetActive(panelName.Equals(LoginPanel.name));
        CreateRoomPanel.SetActive(panelName.Equals(CreateRoomPanel.name));
        LoadingPanel.SetActive(panelName.Equals(LoadingPanel.name));
        RoomListPanel.SetActive(panelName.Equals(RoomListPanel.name));
        InsideRoomPanel.SetActive(panelName.Equals(InsideRoomPanel.name));

        if (bugPanel != null) bugPanel.SetActive(false);
    }
    #endregion

}
