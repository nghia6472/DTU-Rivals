using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using Photon.Realtime;
using System.Text.RegularExpressions;
using ExitGames.Client.Photon;

public class PhotonManager : MonoBehaviourPunCallbacks
{
    [Header("Login UI")]
    public TMP_InputField userNameText;

    [Header("GLOBAL ERROR UI")]
    public GameObject globalBugPanel; 
    public TMP_Text globalBugText;

    [Header("Room UI")]
    public TMP_InputField roomNameText;
    public TMP_Dropdown gameModeDropdown;
    public TMP_InputField passwordInput;

    [Header("Join Password UI")]
    public GameObject joinPasswordPanel;
    public TMP_InputField joinPasswordInput;
    private string selectedRoomName;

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
    [SerializeField] private int minPlayerNameLength = 5;
    [SerializeField] private int minRoomNameLength = 5;

    [SerializeField] private int maxNameLength = 13;
    [SerializeField] private int maxRepeatingChars = 3;

    private Coroutine hideErrorCoroutine;

    #region UnityMethods
    void Start()
    {
        ActivateMyPanel(LoginPanel.name);
        roomListData = new Dictionary<string, RoomInfo>();
        roomListGameobject = new Dictionary<string, GameObject>();
        PhotonNetwork.AutomaticallySyncScene = true;

        if (userNameText != null) userNameText.characterLimit = maxNameLength;
        if (roomNameText != null) roomNameText.characterLimit = maxNameLength;

        HideError();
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

        if (ValidateInput(name, "Tên nhân vật", minPlayerNameLength))
        {
            HideError();
            PhotonNetwork.LocalPlayer.NickName = name;
            PhotonNetwork.ConnectUsingSettings();
            ActivateMyPanel(LoadingPanel.name);
        }
    }

    public void OnClickRoomCreate()
    {
        string roomName = roomNameText.text;
        string password = passwordInput.text;

        if (ValidateInput(roomName, "Tên phòng", minRoomNameLength))
        {
            if (gameModeDropdown.value != 0) 
            {
                ShowGlobalError("Hiện tại chỉ có chế độ 2vs2!");
                gameModeDropdown.value = 0; 
                
                return; 
            }

            int maxPlayers = 4;
            string gameModeName = "2vs2";

            RoomOptions roomOptions = new RoomOptions();
            roomOptions.MaxPlayers = (byte)maxPlayers;

            ExitGames.Client.Photon.Hashtable customRoomProperties = new ExitGames.Client.Photon.Hashtable();
            customRoomProperties.Add("gm", gameModeName);

            if (!string.IsNullOrEmpty(password))
            {
                customRoomProperties.Add("pw", password);
            }
            
            roomOptions.CustomRoomProperties = customRoomProperties;
            roomOptions.CustomRoomPropertiesForLobby = new string[] { "gm", "pw" };

            PhotonNetwork.CreateRoom(roomName, roomOptions);
        }
    }

    public void OnRoomItemClick(string roomName)
    {
        if (roomListData.ContainsKey(roomName))
        {
            RoomInfo info = roomListData[roomName];
            
            if (info.CustomProperties.ContainsKey("pw") && !string.IsNullOrEmpty((string)info.CustomProperties["pw"]))
            {
                selectedRoomName = roomName;
                joinPasswordInput.text = "";
                joinPasswordPanel.SetActive(true);
                joinPasswordPanel.transform.SetAsLastSibling();
            }
            else
            {
                RoomJoinFromList(roomName);
            }
        }
    }

    public void OnConfirmPasswordJoin()
    {
        if (string.IsNullOrEmpty(joinPasswordInput.text))
        {
            ShowGlobalError("Vui lòng nhập mật khẩu!");
            return;
        }

        if (roomListData.ContainsKey(selectedRoomName))
        {
            string correctPass = (string)roomListData[selectedRoomName].CustomProperties["pw"];
            
            if (joinPasswordInput.text == correctPass)
            {
                joinPasswordPanel.SetActive(false);
                RoomJoinFromList(selectedRoomName);
            }
            else
            {
                ShowGlobalError("Mật khẩu sai!");
            }
        }
        else
        {
            ShowGlobalError("Phòng không còn tồn tại!");
            joinPasswordPanel.SetActive(false);
        }
    }

    public void OnCancelPasswordJoin()
    {
        joinPasswordPanel.SetActive(false);
    }

    private bool ValidateInput(string text, string fieldName, int minLength)
    {
        if (string.IsNullOrEmpty(text))
        {
            ShowGlobalError($"Vui lòng nhập {fieldName}!");
            return false;
        }

        if (text.Length < minLength)
        {
            ShowGlobalError($"{fieldName} quá ngắn (Tối thiểu {minLength} ký tự)!");
            return false;
        }

        if (!Regex.IsMatch(text, "^[a-zA-Z0-9_]*$"))
        {
            ShowGlobalError($"{fieldName} không được chứa ký tự đặc biệt!");
            return false;
        }

        string spamPattern = @"(\w)\1{" + maxRepeatingChars + ",}";
        if (Regex.IsMatch(text, spamPattern))
        {
            ShowGlobalError($"{fieldName} không được lặp lại quá nhiều ký tự!");
            return false;
        }

        return true;
    }

    private void ShowGlobalError(string message)
    {
        if (globalBugPanel != null)
        {
            if (hideErrorCoroutine != null) StopCoroutine(hideErrorCoroutine);

            globalBugPanel.SetActive(true);
            globalBugPanel.transform.SetAsLastSibling(); 

            if (globalBugText != null)
            {
                globalBugText.text = message;
            }

            hideErrorCoroutine = StartCoroutine(AutoHideError(3f));
        }
        else
        {
            Debug.LogWarning("Chưa gán Global Bug Panel! Lỗi là: " + message);
        }
    }

    IEnumerator AutoHideError(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideError();
    }

    public void OnCloseBugPanel()
    {
        HideError();
    }

    private void HideError()
    {
        if (globalBugPanel != null) globalBugPanel.SetActive(false);
        if (hideErrorCoroutine != null) StopCoroutine(hideErrorCoroutine);
        hideErrorCoroutine = null;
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

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogWarning("Tạo phòng thất bại: " + message);
        ShowGlobalError("Tên phòng đã tồn tại!");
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
            if(!rooms.IsOpen || !rooms.IsVisible || rooms.RemovedFromList)
            {
                if(roomListData.ContainsKey(rooms.Name)) roomListData.Remove(rooms.Name);
            }
            else
            {
                if(roomListData.ContainsKey(rooms.Name)) roomListData[rooms.Name] = rooms;
                else roomListData.Add(rooms.Name, rooms);
            }
        }

        foreach(RoomInfo roomItem in roomListData.Values)
        {
            GameObject roomListItemObject = Instantiate(roomListPrefabs);
            roomListItemObject.transform.SetParent(roomListParent.transform);
            roomListItemObject.transform.localScale = Vector3.one;
            roomListItemObject.transform.GetChild(0).gameObject.GetComponent<TMP_Text>().text = roomItem.Name;

            string modeDisplay = "Unknown";
            if (roomItem.CustomProperties.ContainsKey("gm"))
            {
                modeDisplay = (string)roomItem.CustomProperties["gm"];
            }
            else 
            {
                if (roomItem.MaxPlayers == 4) modeDisplay = "2vs2";
                else if (roomItem.MaxPlayers == 6) modeDisplay = "3vs3";
                else if (roomItem.MaxPlayers == 10) modeDisplay = "5vs5";
            }
            
            roomListItemObject.transform.GetChild(1).gameObject.GetComponent<TMP_Text>().text = modeDisplay;
            roomListItemObject.transform.GetChild(2).gameObject.GetComponent<Button>().onClick.AddListener(() => OnRoomItemClick(roomItem.Name));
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

        if (joinPasswordPanel != null) joinPasswordPanel.SetActive(false);

        HideError();
    }
    #endregion

}
