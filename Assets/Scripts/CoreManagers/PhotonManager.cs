using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using Photon.Realtime;
using System.Text.RegularExpressions;
using UnityEngine.SceneManagement;
using PlayFab;
using PlayFab.ClientModels;

public class PhotonManager : MonoBehaviourPunCallbacks
{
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

    [Header("Room Description UI")]
    public GameObject descriptionPanel;
    public TMP_Text descRoomNameText;
    public TMP_Text descStatusText;
    public TMP_Text descGameModeText;
    public TMP_Text descMapText; 
    public GameObject joinRoomButtonObj; 

    [Header("Panels")]
    public GameObject LobbyPanel;
    public GameObject joinCreateRoomPanel; 
    public GameObject CreateRoomPanel;
    public GameObject LoadingPanel;
    public GameObject RoomListPanel;
    public GameObject noRoomsMessage; 

    private Dictionary <string, RoomInfo> roomListData;

    public GameObject roomListPrefabs;
    public GameObject roomListParent;

    private Dictionary <string, GameObject> roomListGameobject;

    [Header("Inside Room Panel")]
    public GameObject InsideRoomPanel;
    public GameObject playerListItemPrefab;
    public GameObject playerListItemParent;
    public GameObject PlayButton;

    [Header("Inside Room Info UI")]
    public TMP_Text inRoomNameText;
    public TMP_Text inRoomGameModeText;
    public TMP_Text inRoomMapText;
    
    [Header("Kick Player UI")]
    public GameObject confirmKickPanel;
    public TMP_Text confirmKickText;
    private Player playerToKick;

    [Header("Player Avatars")]
    public AvatarDatabaseSO avatarDatabase;

    [Header("Validation Settings")]
    [SerializeField] private int minRoomNameLength = 5;
    [SerializeField] private int maxNameLength = 13;
    [SerializeField] private int maxRepeatingChars = 3;

    [Header("Lobby UI")]
    public TMP_Text playerNameDisplay;
    public Image myAvatarDisplay;

    private Coroutine hideErrorCoroutine;
    private bool wasKicked = false;
    private bool justLeftRoom = false;
    private float roomListOpenTime = 0f;
    private string mySessionId;

    #region UnityMethods

    private void Awake()
    {
        Application.runInBackground = true;
        PhotonNetwork.KeepAliveInBackground = 300f; 
    }

    void Start()
    {
        mySessionId = PlayerPrefs.GetString("SessionID", "");
        
        StartCoroutine(CheckSessionRoutine());

        roomListData = new Dictionary<string, RoomInfo>();
        roomListGameobject = new Dictionary<string, GameObject>();
        PhotonNetwork.AutomaticallySyncScene = true;

        if (roomNameText != null) roomNameText.characterLimit = maxNameLength;

        HideError();
        
        if (confirmKickPanel != null) confirmKickPanel.SetActive(false);
        if (descriptionPanel != null) descriptionPanel.SetActive(false); 
        if (joinRoomButtonObj != null) joinRoomButtonObj.SetActive(false);
        if (noRoomsMessage != null) noRoomsMessage.SetActive(false); 

        string savedName = PlayerPrefs.GetString("PlayerName", "");
        int savedAvatarID = PlayerPrefs.GetInt("PlayerAvatarIndex", 0);

        if (PhotonNetwork.InRoom)
        {
            if (string.IsNullOrEmpty(PhotonNetwork.LocalPlayer.NickName))
            {
                PhotonNetwork.LocalPlayer.NickName = savedName;
            }

            if (PhotonNetwork.IsMasterClient)
            {
                PhotonNetwork.CurrentRoom.IsOpen = true;
                PhotonNetwork.CurrentRoom.IsVisible = true;
            }

            ActivateMyPanel(InsideRoomPanel.name);
            UpdatePlayerListUI();
            UpdateInsideRoomInfo();
            UpdateLobbyUI(savedName, savedAvatarID);
        }
        else if (PhotonNetwork.IsConnectedAndReady)
        {
            ActivateMyPanel(LobbyPanel.name);
            UpdateLobbyUI(PhotonNetwork.LocalPlayer.NickName, savedAvatarID);
        }
        else if (!string.IsNullOrEmpty(savedName))
        {
            PhotonNetwork.LocalPlayer.NickName = savedName;

            ExitGames.Client.Photon.Hashtable hash = new ExitGames.Client.Photon.Hashtable();
            hash.Add("AvatarID", savedAvatarID);
            PhotonNetwork.LocalPlayer.SetCustomProperties(hash);

            string lastLoginID = PlayerPrefs.GetString("LastLoginID", "");
            if (!string.IsNullOrEmpty(lastLoginID))
            {
                PhotonNetwork.AuthValues = new AuthenticationValues(lastLoginID);
            }

            PhotonNetwork.ConnectUsingSettings();
            ActivateMyPanel(LoadingPanel.name);
        }
        else
        {
            SceneManager.LoadScene("Login Scene"); 
        }
    }

    private IEnumerator CheckSessionRoutine()
    {
        WaitForSeconds waitTime = new WaitForSeconds(5f);
        while (true)
        {
            if (PlayFabClientAPI.IsClientLoggedIn())
            {
                PlayFabClientAPI.GetUserData(new GetUserDataRequest(), result =>
                {
                    if (result.Data != null && result.Data.ContainsKey("SessionID"))
                    {
                        string cloudSession = result.Data["SessionID"].Value;

                        if (!string.IsNullOrEmpty(mySessionId) && cloudSession != mySessionId)
                        {
                            PlayerPrefs.SetString("DisconnectReason", "Tài khoản của bạn đã được đăng nhập ở nơi khác!");
                            PlayerPrefs.Save();
                            
                            if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom();
                            if (PhotonNetwork.IsConnected) PhotonNetwork.Disconnect();
                            
                            SceneManager.LoadScene("Login Scene");
                        }
                    }
                }, error => { });
            }
            yield return waitTime;
        }
    }

    #endregion

    private void UpdateLobbyUI(string playerName, int avatarID)
    {
        if (playerNameDisplay != null) 
            playerNameDisplay.text = playerName;

        if (myAvatarDisplay != null && avatarDatabase != null)
        {
            myAvatarDisplay.sprite = avatarDatabase.GetAvatar(avatarID);
        }
    }

    #region UiMethods
    public void QuitGame()
    {
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Disconnect();
        }

        PlayerPrefs.DeleteKey("PlayerName");
        PlayerPrefs.Save();

        StartCoroutine(LoadLoginSceneSequence("Login Scene")); 
    }

    IEnumerator LoadLoginSceneSequence(string sceneName)
    {
        if (LoadingPanel != null) LoadingPanel.SetActive(true);
        yield return new WaitForSecondsRealtime(0.5f); 

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        float minLoadTime = 2f;
        float timer = 0f;
        
        while (!operation.isDone)
        {
            timer += Time.unscaledDeltaTime;
            
            if (operation.progress >= 0.9f && timer >= minLoadTime)
            {
                operation.allowSceneActivation = true;
            }
            yield return null;
        }
    }

    public void OnClickMainMenuPlay()
    {
        ActivateMyPanel(joinCreateRoomPanel.name);
    }

    public void OnClickRoomCreate()
    {
        if (!PhotonNetwork.IsConnectedAndReady || !PhotonNetwork.InLobby)
        {
            ShowGlobalError("Đang kết nối lại với sảnh, vui lòng đợi...");
            return;
        }

        string roomName = roomNameText.text;
        string password = passwordInput.text;

        if (ValidateInput(roomName, "Tên phòng", minRoomNameLength))
        {
            RoomOptions roomOptions = new RoomOptions();
            ExitGames.Client.Photon.Hashtable customRoomProperties = new ExitGames.Client.Photon.Hashtable();

            if (gameModeDropdown.value == 0)
            {
                roomOptions.MaxPlayers = 4;
                customRoomProperties.Add("gm", "2vs2");
            }
            else 
            {
                ShowGlobalError("Hiện tại chỉ có chế độ 2vs2!");
                gameModeDropdown.value = 0; 
                return; 
            }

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
            selectedRoomName = roomName;
            RoomInfo info = roomListData[roomName];
            if (descriptionPanel != null) descriptionPanel.SetActive(true);
            if (joinRoomButtonObj != null) joinRoomButtonObj.SetActive(true);

            if (descRoomNameText != null) descRoomNameText.text = "Room name: " + info.Name;
            
            string modeDisplay = info.CustomProperties.ContainsKey("gm") ? (string)info.CustomProperties["gm"] : "Unknown";
            if (descGameModeText != null) descGameModeText.text = "Gamemode: " + modeDisplay;

            if (descStatusText != null)
            {
                if (!info.IsOpen) descStatusText.text = "Status: In Battle";
                else if (info.PlayerCount >= info.MaxPlayers && info.MaxPlayers != 0) descStatusText.text = "Status: Room is Full";
                else descStatusText.text = "Status: On Waiting";
            }

            if (descMapText != null) descMapText.text = "Map: DTU University";
        }
    }

    public void OnClickJoinSelectedRoom()
    {
        if (string.IsNullOrEmpty(selectedRoomName) || !roomListData.ContainsKey(selectedRoomName))
        {
            ShowGlobalError("Vui lòng chọn một phòng ở danh sách bên trái!");
            return;
        }

        RoomInfo info = roomListData[selectedRoomName];

        if (!info.IsOpen)
        {
            ShowGlobalError("Phòng này đã bắt đầu!");
            return; 
        }

        if (info.PlayerCount >= info.MaxPlayers && info.MaxPlayers != 0)
        {
            ShowGlobalError("Phòng đã đầy!");
            return;
        }

        if (info.CustomProperties.ContainsKey("pw") && !string.IsNullOrEmpty((string)info.CustomProperties["pw"]))
        {
            joinPasswordInput.text = "";
            joinPasswordPanel.SetActive(true);
            joinPasswordPanel.transform.SetAsLastSibling();
        }
        else
        {
            RoomJoinFromList(selectedRoomName);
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
    }

    public void OnCancelPasswordJoin()
    {
        if (joinPasswordPanel != null) joinPasswordPanel.SetActive(false);
    }

    public void OnJoinRandomRoomClick()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            ShowGlobalError("Chưa kết nối máy chủ!");
            return;
        }

        List<string> validRooms = new List<string>();

        foreach (RoomInfo room in roomListData.Values)
        {
            if (room.IsOpen && room.IsVisible && room.PlayerCount < room.MaxPlayers)
            {
                bool hasPassword = room.CustomProperties.ContainsKey("pw") && !string.IsNullOrEmpty((string)room.CustomProperties["pw"]);
                if (!hasPassword)
                {
                    validRooms.Add(room.Name);
                }
            }
        }

        if (validRooms.Count > 0)
        {
            int randomIndex = Random.Range(0, validRooms.Count);
            PhotonNetwork.JoinRoom(validRooms[randomIndex]);
        }
        else
        {
            ShowGlobalError("Không tìm thấy phòng phù hợp!");
        }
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

            if (globalBugText != null) globalBugText.text = message;

            hideErrorCoroutine = StartCoroutine(AutoHideError(3f));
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
        ActivateMyPanel(joinCreateRoomPanel.name);
    }

    public void RoomListBtnClicked()
    {
        ActivateMyPanel(RoomListPanel.name);
    }

    public void BackFromRoomList()
    {
        ActivateMyPanel(joinCreateRoomPanel.name);
    }

    public void BackToMainMenu()
    {
        ActivateMyPanel(LobbyPanel.name);
    }

    public void OnClickLeaveRoomButton()
    {
        if(PhotonNetwork.InRoom)
        {
            justLeftRoom = true; 
            ActivateMyPanel(LoadingPanel.name); 
            PhotonNetwork.LeaveRoom(); 
        }
        else
        {
            ActivateMyPanel(joinCreateRoomPanel.name);
        }
    }

    public void OpenConfirmKickPanel(Player targetPlayer)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            playerToKick = targetPlayer;
            if (confirmKickPanel != null)
            {
                confirmKickPanel.SetActive(true);
                confirmKickPanel.transform.SetAsLastSibling(); 
                if (confirmKickText != null) confirmKickText.text = "Want to kick this player?";
            }
        }
    }

    public void ConfirmKickPlayer()
    {
        if (PhotonNetwork.IsMasterClient && playerToKick != null)
        {
            photonView.RPC("RPC_BeKicked", playerToKick);
        }
        CloseConfirmKickPanel();
    }

    public void CloseConfirmKickPanel()
    {
        playerToKick = null;
        if (confirmKickPanel != null) confirmKickPanel.SetActive(false);
    }

    [PunRPC]
    private void RPC_BeKicked()
    {
        wasKicked = true;
        PhotonNetwork.LeaveRoom();
    }
    #endregion

    #region PHOTON_CALLBACKS
    public override void OnConnectedToMaster()
    {
        if (!PhotonNetwork.InLobby)
        {
            PhotonNetwork.JoinLobby();
        }
    }

    public override void OnJoinedLobby()
    {
        if (!PhotonNetwork.InRoom)
        {
            if (PlayerPrefs.GetInt("RoomDisbanded", 0) == 1)
            {
                ActivateMyPanel(RoomListPanel.name);
                ShowGlobalError("Phòng đã giải tán");
                PlayerPrefs.SetInt("RoomDisbanded", 0); 
                PlayerPrefs.Save();
            }
            else if (wasKicked)
            {
                ActivateMyPanel(RoomListPanel.name);
                ShowGlobalError("Bạn đã bị kick khỏi phòng!");
                wasKicked = false;
            }
            else
            {
                if (justLeftRoom)
                {
                    ActivateMyPanel(RoomListPanel.name);
                    justLeftRoom = false; 
                }
                else 
                {
                    ActivateMyPanel(LobbyPanel.name);
                }
            }

            int savedAvatarID = PlayerPrefs.GetInt("PlayerAvatarIndex", 0);
            UpdateLobbyUI(PhotonNetwork.LocalPlayer.NickName, savedAvatarID);
        }
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        ShowGlobalError("Tên phòng đã tồn tại hoặc mạng không ổn định!");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        if (returnCode == ErrorCode.GameFull) ShowGlobalError("Phòng đã đầy!");
        else if (returnCode == ErrorCode.GameClosed) ShowGlobalError("Phòng này đã đóng hoặc đang trong trận!");
        else ShowGlobalError("Không thể tham gia phòng: " + message);
        
        ActivateMyPanel(RoomListPanel.name);
    }

    public override void OnJoinedRoom()
    {
        ActivateMyPanel(LoadingPanel.name);
        StartCoroutine(TransitionToInsideRoom());
    }

    private IEnumerator TransitionToInsideRoom()
    {
        yield return new WaitForSecondsRealtime(1f);
        ActivateMyPanel(InsideRoomPanel.name);
        UpdatePlayerListUI();
        UpdateInsideRoomInfo();
    }

    private void UpdateInsideRoomInfo()
    {
        if (PhotonNetwork.InRoom)
        {
            if (inRoomNameText != null) inRoomNameText.text = "Room name: " + PhotonNetwork.CurrentRoom.Name;
            string modeDisplay = PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey("gm") ? 
                                 (string)PhotonNetwork.CurrentRoom.CustomProperties["gm"] : "Unknown";
            if (inRoomGameModeText != null) inRoomGameModeText.text = "Gamemode: " + modeDisplay;
            if (inRoomMapText != null) inRoomMapText.text = "Map: DTU University";
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        ShowGlobalError($"{newPlayer.NickName} đã vào phòng!");
        UpdatePlayerListUI();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        ShowGlobalError($"{otherPlayer.NickName} đã rời phòng!");
        UpdatePlayerListUI();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        if (PhotonNetwork.InRoom)
        {
            PlayerPrefs.SetInt("RoomDisbanded", 1);
            PlayerPrefs.Save();
            PhotonNetwork.LeaveRoom(); 
        }
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (changedProps.ContainsKey("AvatarID") && PhotonNetwork.InRoom)
        {
            UpdatePlayerListUI();
        }
    }

    private void UpdatePlayerListUI()
    {
        if (playerListItemParent == null) return; 

        for (int i = playerListItemParent.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = playerListItemParent.transform.GetChild(i);
            if (child != null && child.gameObject != null)
            {
                Destroy(child.gameObject);
            }
        }

        foreach (Player p in PhotonNetwork.PlayerList)
        {
            GameObject playerListItem = Instantiate(playerListItemPrefab, playerListItemParent.transform);
            playerListItem.transform.localScale = Vector3.one;
            playerListItem.name = p.ActorNumber.ToString();
            
            if (playerListItem.transform.childCount > 1)
            {
                playerListItem.transform.GetChild(1).GetComponent<TMP_Text>().text = p.NickName;
            }

            if (p.CustomProperties.ContainsKey("AvatarID") && avatarDatabase != null)
            {
                int avatarID = (int)p.CustomProperties["AvatarID"];
                Sprite avatarSprite = avatarDatabase.GetAvatar(avatarID);

                if (avatarSprite != null)
                {
                    if (playerListItem.transform.childCount > 0)
                    {
                        Transform maskTransform = playerListItem.transform.GetChild(0);
                        if (maskTransform.childCount > 0)
                        {
                            Image avatarImage = maskTransform.GetChild(0).GetComponent<Image>();
                            if (avatarImage != null)
                            {
                                avatarImage.sprite = avatarSprite;
                            }
                        }
                    }
                }
            }

            if (playerListItem.transform.childCount > 2)
            {
                Button kickBtn = playerListItem.transform.GetChild(2).GetComponent<Button>();
                if (kickBtn != null)
                {
                    kickBtn.gameObject.SetActive(PhotonNetwork.IsMasterClient && !p.IsLocal);
                    kickBtn.onClick.RemoveAllListeners();
                    kickBtn.onClick.AddListener(() => OpenConfirmKickPanel(p));
                }
            }

            if (playerListItem.transform.childCount > 3)
            {
                GameObject crownIcon = playerListItem.transform.GetChild(3).gameObject;
                if (crownIcon != null)
                {
                    crownIcon.SetActive(p.IsMasterClient);
                }
            }
        }

        if (PlayButton != null) PlayButton.SetActive(PhotonNetwork.IsMasterClient);
    }

    public void OnClickPlayButton()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            if (PhotonNetwork.CurrentRoom.PlayerCount < 2)
            {
                ShowGlobalError("Cần ít nhất 2 người chơi để bắt đầu trận đấu!");
                return;
            }

            PhotonNetwork.CurrentRoom.IsOpen = false; 
            PhotonNetwork.CurrentRoom.IsVisible = false; 
            PhotonNetwork.LoadLevel("Game"); 
        }
    }

    public override void OnLeftRoom()
    {
        CloseConfirmKickPanel();

        if (roomNameText != null) roomNameText.text = "";
        if (passwordInput != null) passwordInput.text = "";
        if (gameModeDropdown != null) gameModeDropdown.value = 0;
        if (joinPasswordInput != null) joinPasswordInput.text = "";
        
        if (playerListItemParent != null)
        {
            for (int i = playerListItemParent.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = playerListItemParent.transform.GetChild(i);
                if (child != null && child.gameObject != null)
                {
                    Destroy(child.gameObject);
                }
            }
        }
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        ClearRoomList();

        foreach (RoomInfo rooms in roomList)
        {
            if(!rooms.IsVisible || rooms.RemovedFromList)
            {
                if(roomListData.ContainsKey(rooms.Name)) roomListData.Remove(rooms.Name);
            }
            else
            {
                if(roomListData.ContainsKey(rooms.Name)) roomListData[rooms.Name] = rooms;
                else roomListData.Add(rooms.Name, rooms);
            }
        }

        if (noRoomsMessage != null && RoomListPanel != null && RoomListPanel.activeInHierarchy)
        {
            if (Time.time - roomListOpenTime > 0.5f)
            {
                noRoomsMessage.SetActive(roomListData.Count == 0);
            }
        }

        foreach(RoomInfo roomItem in roomListData.Values)
        {
            if (roomListParent == null) break; 

            GameObject roomListItemObject = Instantiate(roomListPrefabs);
            roomListItemObject.transform.SetParent(roomListParent.transform, false);
            roomListItemObject.transform.localScale = Vector3.one;
            
            roomListItemObject.transform.GetChild(0).gameObject.GetComponent<TMP_Text>().text = roomItem.Name;
            
            Button itemBtn = roomListItemObject.GetComponent<Button>();
            if (itemBtn != null)
            {
                itemBtn.onClick.RemoveAllListeners();
                itemBtn.onClick.AddListener(() => OnRoomItemClick(roomItem.Name)); 
            }

            roomListGameobject.Add(roomItem.Name, roomListItemObject);  
        }
    }

    public override void OnLeftLobby()
    {
        ClearRoomList();
        roomListData.Clear();
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.Log("Bị ngắt kết nối. Lý do: " + cause.ToString());

        if (cause != DisconnectCause.DisconnectByClientLogic) 
        {
            PlayerPrefs.SetString("DisconnectReason", "Mất kết nối với máy chủ: " + cause.ToString());
        }

        SceneManager.LoadScene("Login Scene"); 
    }
    #endregion

    #region Public_Methods
    public void RoomJoinFromList(string roomName)
    {
        PhotonNetwork.JoinRoom(roomName);
    }

    public void ClearRoomList()
    {
        foreach(var v in roomListGameobject.Values)
        {
            if (v != null) Destroy(v); 
        }
        roomListGameobject.Clear();
    }

    public void ActivateMyPanel(string panelName)
    {
        if (LobbyPanel != null) 
        {
            if (panelName.Equals(InsideRoomPanel.name))
            {
                LobbyPanel.SetActive(false);
            }
            else
            {
                LobbyPanel.SetActive(panelName.Equals(LobbyPanel.name));
            }
        }

        if (joinCreateRoomPanel != null) joinCreateRoomPanel.SetActive(panelName.Equals(joinCreateRoomPanel.name));
        if (CreateRoomPanel != null) CreateRoomPanel.SetActive(panelName.Equals(CreateRoomPanel.name));
        if (LoadingPanel != null) LoadingPanel.SetActive(panelName.Equals(LoadingPanel.name));
        if (RoomListPanel != null) RoomListPanel.SetActive(panelName.Equals(RoomListPanel.name));
        if (InsideRoomPanel != null) InsideRoomPanel.SetActive(panelName.Equals(InsideRoomPanel.name));
        if (joinPasswordPanel != null) joinPasswordPanel.SetActive(false);

        if (panelName.Equals(RoomListPanel.name))
        {
            selectedRoomName = "";
            if (descriptionPanel != null) descriptionPanel.SetActive(false);
            if (joinRoomButtonObj != null) joinRoomButtonObj.SetActive(false);
            
            roomListOpenTime = Time.time;
            if (noRoomsMessage != null)
            {
                noRoomsMessage.SetActive(false);
                StartCoroutine(ShowNoRoomsMessageDelayed());
            }
        }
        else
        {
            if (noRoomsMessage != null) noRoomsMessage.SetActive(false);
        }

        HideError();
    }

    IEnumerator ShowNoRoomsMessageDelayed()
    {
        yield return new WaitForSeconds(1.25f); 
        if (RoomListPanel != null && RoomListPanel.activeInHierarchy)
        {
            if (noRoomsMessage != null) noRoomsMessage.SetActive(roomListData.Count == 0);
        }
    }
    #endregion
}