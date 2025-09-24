using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;
using System;




public class SessionManager : MonoBehaviour
{
    //private const string backendUrl = "https://base-maze.vercel.app/api/game-session/";
    private const string backendUrl = "https://base-maze.vercel.app/api/game-session/";
    private string sessionToken;
    private long userId;
    private long referrerId;
    public bool isDataLoaded = false;
    
    
    public TMP_Text balanceText;
    
    public TMP_Text levelText; 
    
    private int skinSelected;
    public int level;
    public int balance; 
    public int tormentorKillings; 
    public string preferredWallet;
    public string referralLink;
    private int dailyLogins;
    public bool canClaim;
    public string profilePhoto;
    private string claimingDate;
    private string walletAddress;
    private DailyLoginDays dailyLoginDays;
    public static SessionManager Instance { get; private set; }
    public LevelProgress[] levelProgress;
    public Skins[] skins;
    public UserData userData; 
    public event Action OnUserDataFetched;
    public CoinManager coinManager;
    public WalletManager walletManager;
    private string referrerUserName;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); 
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); 
        }
    }

    

    void Start()
    {
        NewUser simulatedUser = new NewUser
    {
        id = 6684175965,
        first_name = "Victor",
        last_name = "Doe",
        username = "VictorJRamirez",
        language_code = "en",
        allows_write_to_pm = true,
        photo_url = "https://t.me/i/userpic/320/3C4f-kbS9N6X6NoMXcW-JXKuWIApnUl9ffTKhlFff4oRNTych1gdueXn82setqC9.svg" 
    };

    
        UserWrapper wrapper = new UserWrapper
    {
        user = simulatedUser
    };

    string jsonData = JsonUtility.ToJson(wrapper);
    Debug.Log("Simulating Telegram launch. Sending user data: " + jsonData);
    StartCoroutine(SendUserDataToServer(jsonData));

    
        if (levelText != null)
        {
            levelText.text = level.ToString();
        }
    }

    
    public void RegisterCoinManager(CoinManager cm)
{
    coinManager = cm;
    Debug.Log("✅ CoinManager registered!");
}
    public void RegisterWalletManager(WalletManager wm)
{
    walletManager = wm;
    Debug.Log("✅ WalletManager registered!");
}

    

    public void ReceiveUserData(string jsonData)
    {
        Debug.Log("Received user data on ReceiveUserData: " + jsonData);

        try
        {
            UserWrapper wrapper = JsonUtility.FromJson<UserWrapper>(jsonData);

            if (wrapper != null && wrapper.user != null)
            {
                Debug.Log("User ID: " + wrapper.user.id);
                Debug.Log("Username: " + wrapper.user.username);
                Debug.Log("Photo URL: " + wrapper.user.photo_url);
                StartCoroutine(SendUserDataToServer(jsonData));
                if(wrapper.referralCode != 0){
                    referrerUserName = wrapper.referrerUserName;
                    LoadReferralScene();
                }
            }
            else
            {
                Debug.LogError("Error: Missing user data.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to parse user data: " + e.Message);
        }
    }

    private IEnumerator SendUserDataToServer(string jsonData)
    {
        //string url = "https://base-maze.vercel.app/api/start-newsession";  
        string url = "https://base-maze.vercel.app/api/start-newsession";  
        UnityWebRequest request = new(url, "POST");

        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);  // Convert the JSON data to bytes
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);  // Attach the raw byte data to the POST request
        request.downloadHandler = new DownloadHandlerBuffer();  // Receive the server response

        // Set the appropriate headers
        request.SetRequestHeader("Content-Type", "application/json");

        // Wait for the request to complete
        yield return request.SendWebRequest();

        // Check the response from the server
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error sending data to server: " + request.error);
        }
        else
        {
            // Handle the server response
            string jsonResponse = request.downloadHandler.text;
            Debug.Log("Response from server: " + jsonResponse);
            
            // You can call another method here to handle the response
            HandleFirstUserData(jsonResponse);
        }
    }

    
private void LoadReferralScene()
{
    Debug.Log("Loading Referral Scene...");

    if (!string.IsNullOrEmpty(referrerUserName))
    {
        Debug.Log($"referrerUserName: " + referrerUserName);
        StartCoroutine(WaitForNotificationPopup($"You were referred by @{referrerUserName}"));
    }
}

private IEnumerator WaitForNotificationPopup(string text)
{
    float timeout = 5f; // seconds
    float timer = 0f;

    while (NotificationPopup.Instance == null && timer < timeout)
    {
        yield return null; // wait 1 frame
        timer += Time.deltaTime;
    }

    if (NotificationPopup.Instance != null)
    {
        Debug.Log("✅ NotificationPopup.Instance is now ready.");
        NotificationPopup.Instance.Show($"{text}");
    }
    else
    {
        Debug.LogWarning("⚠️ NotificationPopup.Instance never became ready (timed out).");
    }
}


private void LoadMainScene()
{
    Debug.Log("Loading Main Scene...");
    SceneManager.LoadScene("MainScene");
}

    public IEnumerator FetchUserData()
{
        //string url = $"https://base-maze.vercel.app/api/update-user/{userId}";
        string url = $"https://base-maze.vercel.app/api/update-user/{userId}";
    UnityWebRequest www = UnityWebRequest.Get(url);
    yield return www.SendWebRequest();
    if (www.result != UnityWebRequest.Result.Success)
    {
        Debug.LogError("Error fetching user data: " + www.error);
    }
    else
    {
        string jsonResponse = www.downloadHandler.text;
        Debug.Log("RESPONSE FROM SERVER: " + jsonResponse);
        HandleUserData(jsonResponse); 
    }
}

public void HandleFirstUserData(string jsonData)
{
    Debug.Log("Received user data on HandleFirstUserData: " + jsonData);

    try
    {
        UserResponse response = JsonUtility.FromJson<UserResponse>(jsonData);

        if (response != null && response.success && response.userData != null)
        {
            userData = response.userData;
            skins = userData.skins;
            balance = userData.balance;
            dailyLogins = userData.dailyLogins;
            canClaim = userData.canClaim;
            claimingDate = userData.claimingDate;
            skinSelected = userData.skinSelected;
            profilePhoto = userData.profilePhoto;
            sessionToken = userData.sessionToken;
            preferredWallet = userData.preferredWallet;
            walletAddress = userData.walletAddress;
            referrerId = userData.referrerId;
            referralLink = userData.referralLink;
            Debug.Log("PREFERRED WALLET ON SESSION MANAGER: " + preferredWallet);
            OnUserDataFetched?.Invoke();
        }
        else
        {
            Debug.LogError("Error: Invalid session response or missing user data on HandleFirstUserData.");
        }
    }
    catch (System.Exception e)
    {
        Debug.LogError("Failed to parse user data: " + e.Message);
    }
}

public void HandleUserData(string jsonData)
{
    Debug.Log("Received user data on HandleUserData: " + jsonData);

    try
    {
        UserResponse response = JsonUtility.FromJson<UserResponse>(jsonData);

        if (response != null && response.success && response.userData != null)
        {
            userData = response.userData;
            skins = userData.skins;
            balance = userData.balance;
            dailyLogins = userData.dailyLogins;
            canClaim = userData.canClaim;
            claimingDate = userData.claimingDate;
            skinSelected = userData.skinSelected;
            profilePhoto = userData.profilePhoto;
            preferredWallet = userData.preferredWallet;
            walletAddress = userData.walletAddress;
            referrerId = userData.referrerId;
            referralLink = userData.referralLink;
            Debug.Log("PREFERRED WALLET ON SESSION MANAGER: " + preferredWallet);
            OnUserDataFetched?.Invoke();
        }
        else
        {
            Debug.LogError("Error: Invalid session response or missing user data on HandleUserData.");
        }
    }
    catch (System.Exception e)
    {
        Debug.LogError("Failed to parse user data: " + e.Message);
    }
}


    

public IEnumerator UpdateBalance(long amount)
    {
        userId = userData.id;
        Debug.Log("sessionToken on update score" + sessionToken);
        Debug.Log($"amount: {amount}");
        Debug.Log($"userId: {userId}");

        UpdateScoreUser requestData = new()
        {
            userId = userId,
            score = amount,
            sessionToken = sessionToken
        };

        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log("Sending JSON Data to Server: " + jsonData);
        if (string.IsNullOrEmpty(jsonData))
        {
            Debug.LogError("JSON data is null or empty.");
            yield break;
        }
        //UnityWebRequest www = new("https://base-maze.vercel.app/api/cashout", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/cashout", UnityWebRequest.kHttpVerbPOST);
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
        www.uploadHandler = new UploadHandlerRaw(jsonToSend);
        www.SetRequestHeader("Content-Type", "application/json");
        www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/cashout");
        Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/cashout");
        yield return www.SendWebRequest();
        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error updating level progress: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("Server Response: " + jsonResponse);
            HandleTileScoreResponse(jsonResponse);
        }
    }
    

private void HandleTileScoreResponse(string jsonResponse)
{
    Debug.Log("Handling response: " + jsonResponse);
    ServerResponse response = JsonUtility.FromJson<ServerResponse>(jsonResponse);
        if (response.success)
        {
            StartCoroutine(FetchUserData());
        
        }
        else
        {
            Debug.LogError("Failed to update tile score: " + response.message);
        }
}


    public IEnumerator UpdateLoginsOnServer(int logins)
    {
        Debug.Log("SENDING LOGINS FOR USER");
            dailyLogins = logins;
            userId = userData.id;
            if (userId == 0)
            {
                userId = userData.userId;
            }
            UpdateLoginsRequest requestData = new()
            {
                userId = userId,
                dailyLogins = dailyLogins++,
                balance = balance,
                sessionToken = sessionToken
            };
            string jsonData = JsonUtility.ToJson(requestData);
            Debug.Log("Sending JSON Data to Server: " + jsonData);
            if (string.IsNullOrEmpty(jsonData))
            {
                Debug.LogError("JSON data is null or empty.");
                Debug.Log("Failed to create JSON data.");
                yield break;
            }

        //UnityWebRequest www = new("https://base-maze.vercel.app/api/daily-logins", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/daily-logins", UnityWebRequest.kHttpVerbPOST);
            byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
            www.uploadHandler = new UploadHandlerRaw(jsonToSend);
            www.SetRequestHeader("Content-Type", "application/json");
            www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: " + "https://base-maze.vercel.app/api/daily-logins");
        Debug.Log("Sending POST request to: " + "https://base-maze.vercel.app/api/daily-logins");
            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Error updating hints: " + www.error);
                Debug.Log("Error updating hints: " + www.error);
            }
            else
            {
                string jsonResponse = www.downloadHandler.text;
                Debug.Log("Server Response: " + jsonResponse);
                HandleUpdateLoginsResponse(jsonResponse);
            }

    }

    public IEnumerator UpdateWalletOnServer(string wallet)
    {
        Debug.Log("SENDING wallet FOR USER");
            preferredWallet = wallet;
            userId = userData.id;
            if (userId == 0)
            {
                userId = userData.userId;
            }
            UpdateWalletUser requestData = new()
            {
                userId = userId,
                preferredWallet = wallet
            };
            string jsonData = JsonUtility.ToJson(requestData);
            Debug.Log("Sending JSON Data to Server: " + jsonData);
            if (string.IsNullOrEmpty(jsonData))
            {
                Debug.LogError("JSON data is null or empty.");
                Debug.Log("Failed to create JSON data.");
                yield break;
            }

        //UnityWebRequest www = new("https://base-maze.vercel.app/api/preferred-wallet-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/preferred-wallet-user", UnityWebRequest.kHttpVerbPOST);
            byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
            www.uploadHandler = new UploadHandlerRaw(jsonToSend);
            www.SetRequestHeader("Content-Type", "application/json");
            www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: " + "https://base-maze.vercel.app/api/preferred-wallet-user");
        Debug.Log("Sending POST request to: " + "https://base-maze.vercel.app/api/preferred-wallet-user");
            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Error updating hints: " + www.error);
                Debug.Log("Error updating hints: " + www.error);
            }
            else
            {
                string jsonResponse = www.downloadHandler.text;
                Debug.Log("Server Response: " + jsonResponse);
                HandleWalletResponse(jsonResponse);
            }
    }

    public IEnumerator UpdateWalletAddressOnServer(string address)
    {
        Debug.Log("SENDING wallet FOR USER");
            walletAddress = address;
            userId = userData.id;
            if (userId == 0)
            {
                userId = userData.userId;
            }
            UpdateWalletAddressUser requestData = new()
            {
                userId = userId,
                walletAddress = address
            };
            string jsonData = JsonUtility.ToJson(requestData);
            Debug.Log("Sending JSON Data to Server: " + jsonData);
            if (string.IsNullOrEmpty(jsonData))
            {
                Debug.LogError("JSON data is null or empty.");
                Debug.Log("Failed to create JSON data.");
                yield break;
            }

        //UnityWebRequest www = new("https://base-maze.vercel.app/api/wallet-address-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/wallet-address-user", UnityWebRequest.kHttpVerbPOST);
            byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
            www.uploadHandler = new UploadHandlerRaw(jsonToSend);
            www.SetRequestHeader("Content-Type", "application/json");
            www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: " + "https://base-maze.vercel.app/api/wallet-address-user");
        Debug.Log("Sending POST request to: " + "https://base-maze.vercel.app/api/wallet-address-user");
            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Error updating hints: " + www.error);
                Debug.Log("Error updating hints: " + www.error);
            }
            else
            {
                string jsonResponse = www.downloadHandler.text;
                Debug.Log("Server Response: " + jsonResponse);
                HandleWalletResponse(jsonResponse);
            }
    }

    private void HandleUpdateReferralsResponse(string jsonResponse)
    {
        Debug.Log("Handling response: " + jsonResponse);
        UpdateLoginsResponse response = JsonUtility.FromJson<UpdateLoginsResponse>(jsonResponse);
        if (response.success)
        {
            balance += 25000;
            
            AudioManager.instance.PlayUpdateBalance();
            NotificationPopup.Instance.Show($"You earn 25000 PCTN !!!");
            coinManager.ShowMissionCoins(25000);
            StartCoroutine(FetchUserData());
            Debug.Log("referrals updated successfully.");
        }
        else
        {
            Debug.Log("Failed to update Daily logins: " + response.message);
        }
    }

    private void HandleUpdateMissionsResponse(string jsonResponse)
    {
        Debug.Log("Handling response: " + jsonResponse);
        UpdateLoginsResponse response = JsonUtility.FromJson<UpdateLoginsResponse>(jsonResponse);
        if (response.success)
        {
            balance += response.reward;
            Debug.Log("Added reward: " + response.reward + ". New balance: " + balance);
            StartCoroutine(FetchUserData());
            AudioManager.instance.PlayUpdateBalance();
            MissionUI.EnableEligibleClaimButtons();
            NotificationPopup.Instance.Show($"You earn {response.reward} PCTN !!!");
            if (balanceText != null)
        {
            balanceText.text = balance.ToString("N0") + " PCTN"; 
            
        }
            Debug.Log("Daily logins updated successfully.");
        }
        else
        {
            Debug.Log("Failed to update Daily logins: " + response.message);
        }
    }

    private void HandleUpdateLoginsResponse(string jsonResponse)
    {
        Debug.Log("Handling response: " + jsonResponse);
        UpdateLoginsResponse response = JsonUtility.FromJson<UpdateLoginsResponse>(jsonResponse);
        if (response.success)
        {
            balance += response.reward;
            Debug.Log("Added reward: " + response.reward + ". New balance: " + balance);
            StartCoroutine(FetchUserData());
            coinManager.ShowDailyLoginCoins(response.reward);
            NotificationPopup.Instance.Show($"You earn {response.reward} PCTN !!!");
            dailyLoginDays = FindFirstObjectByType<DailyLoginDays>();
            if (dailyLoginDays != null) {
                Debug.LogWarning("updateCountdown called from session manager");
                dailyLoginDays.UpdateCountdown();
            } else {
                Debug.LogWarning("dailyLoginDays not found in the scene.");
            }
            Debug.Log("Daily logins updated successfully.");
        }
        else
        {
            Debug.Log("Failed to update Daily logins: " + response.message);
        }
    }
    

    private void HandleWalletResponse(string jsonResponse)
    {
        Debug.Log("Handling response: " + jsonResponse);
        ServerResponse response = JsonUtility.FromJson<ServerResponse>(jsonResponse);
        if (response.success)
        {
            
            Debug.Log("WALLET SUCCESFULLY UPDATED ON SERVER");
            
        }
        else
        {
            Debug.Log("Failed to update WALLET FOR ADMIN: " + response.message);
        }
    }


    public IEnumerator UpdateSkinSelected(int skin)
    {
        skinSelected = skin;
            userId = userData.id;
            if (userId == 0)
            {
                userId = userData.userId;
            }
            UpdateSkinUser requestData = new()
            {
                userId = userId,
                skinSelected = skin
            };
            string jsonData = JsonUtility.ToJson(requestData);
            Debug.Log("Sending JSON Data to Server: " + jsonData);
            if (string.IsNullOrEmpty(jsonData))
            {
                Debug.LogError("JSON data is null or empty.");
                Debug.Log("Failed to create JSON data.");
                yield break;
            }

        //UnityWebRequest www = new("https://base-maze.vercel.app/api/skinSelectedUser", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/skinSelectedUser", UnityWebRequest.kHttpVerbPOST);
            byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
            www.uploadHandler = new UploadHandlerRaw(jsonToSend);
            www.SetRequestHeader("Content-Type", "application/json");
            www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: " + "https://base-maze.vercel.app/api/skinSelectedUser");
        Debug.Log("Sending POST request to: " + "https://base-maze.vercel.app/api/skinSelectedUser");
            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Error updating hints: " + www.error);
            }
            else
            {
                string jsonResponse = www.downloadHandler.text;
                Debug.Log("Server Response: " + jsonResponse);
                HandleSkinSelectedResponse(jsonResponse);
            }
    }

    private void HandleSkinSelectedResponse(string jsonResponse)
    {
        Debug.Log("Handling response: " + jsonResponse);
        ServerResponse response = JsonUtility.FromJson<ServerResponse>(jsonResponse);
        if (response.success)
        {
            Debug.Log("Skin selected updated successfully.");
            InventoryManager inventoryManager = FindFirstObjectByType<InventoryManager>();
            inventoryManager.ResetBackButton();
            StartCoroutine(FetchUserData());
        }
        else
        {
            Debug.Log("Failed to update Daily logins: " + response.message);
        }
    }

    private IEnumerator UpdateLevelProgressOnServer(LevelProgress updatedLevel)
{
    userId = userData.id;
        if (userId == 0)
            {
                userId = userData.userId;
            }
        UpdateLevelUser requestData = new()
        {
            userId = userId,
            id = updatedLevel.id,
            isU = updatedLevel.isU
        };
        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log("Sending JSON Data to Server: " + jsonData);
        if (string.IsNullOrEmpty(jsonData))
        {
            Debug.LogError("JSON data is null or empty.");
            yield break;
        }
        //UnityWebRequest www = new("https://base-maze.vercel.app/api/update-level-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/update-level-user", UnityWebRequest.kHttpVerbPOST);
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
        www.uploadHandler = new UploadHandlerRaw(jsonToSend);
        www.SetRequestHeader("Content-Type", "application/json");
        www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/update-level-user");
        Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/update-level-user");
        yield return www.SendWebRequest();
        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error updating level progress: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("Server Response: " + jsonResponse);
            HandleUpdateLevelResponse(jsonResponse);
        }
}

private void HandleUpdateLevelResponse(string jsonResponse)
{
    Debug.Log("Handling response: " + jsonResponse);
    ServerResponse response = JsonUtility.FromJson<ServerResponse>(jsonResponse);
    if (response.success)
    {
        Debug.Log("Level progress updated successfully.");
        StartCoroutine(FetchUserData());
    }
    else
    {
        Debug.LogError("Failed to update level progress: " + response.message);
    }
}

public IEnumerator SkinPurchase(int skinId,int price)
{
    userId = userData.id;
        if (userId == 0)
            {
                userId = userData.userId;
            }
        Debug.Log($"Buying skin: {skinId}");
        Debug.Log($"User balance: {balance}");
        Debug.Log($"User id: {userId}");
        
        SkinPurchaseUser requestData = new()
        {
            userId = userId,
            skinId = skinId,
            balance = balance
        };

        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log("Sending JSON Data to Server: " + jsonData);
        if (string.IsNullOrEmpty(jsonData))
        {
            Debug.LogError("JSON data is null or empty.");
            yield break;
        }
        //UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-skinNumber-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-skinNumber-user", UnityWebRequest.kHttpVerbPOST);
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
        www.uploadHandler = new UploadHandlerRaw(jsonToSend);
        www.SetRequestHeader("Content-Type", "application/json");
        www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-skinNumber-user");
        Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-skinNumber-user");
        yield return www.SendWebRequest();
        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error updating level progress: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("Server Response: " + jsonResponse);
            HandleSkinPurchaseResponse(jsonResponse);
        }
}

private void HandleSkinPurchaseResponse(string jsonResponse)
{
    Debug.Log("Handling response: " + jsonResponse);
    ServerResponse response = JsonUtility.FromJson<ServerResponse>(jsonResponse);
    if (response.success)
    {
        StartCoroutine(FetchUserData());
        Debug.Log("Data updated on server and game");
    }
    else
    {
        Debug.LogError("Failed to update level progress: " + response.message);
    }
}

public IEnumerator UpdateScore(long amount,int pellets, int powerPellets, int ghostsEaten)
{
    userId = userData.id;
        if (userId == 0)
            {
                userId = userData.userId;
            }
        Debug.Log("sessionToken on update score" + sessionToken);
        Debug.Log($"amount: {amount}");

        UpdateScoreUser requestData = new()
        {
            userId = userId,
            score = amount,
            pelletsEaten = pellets,
            powerPelletsEaten = powerPellets,
            ghostsEaten = ghostsEaten,
            sessionToken = sessionToken
        };

        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log("Sending JSON Data to Server: " + jsonData);
        if (string.IsNullOrEmpty(jsonData))
        {
            Debug.LogError("JSON data is null or empty.");
            yield break;
        }
        //UnityWebRequest www = new("https://base-maze.vercel.app/api/update-balance-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/update-balance-user", UnityWebRequest.kHttpVerbPOST);
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
        www.uploadHandler = new UploadHandlerRaw(jsonToSend);
        www.SetRequestHeader("Content-Type", "application/json");
        www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/update-balance-user");
        Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/update-balance-user");
        yield return www.SendWebRequest();
        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error updating level progress: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("Server Response: " + jsonResponse);
            HandleScoreResponse(jsonResponse);
        }
}

private void HandleScoreResponse(string jsonResponse)
{
    Debug.Log("Handling response: " + jsonResponse);
    ServerResponse response = JsonUtility.FromJson<ServerResponse>(jsonResponse);
    if (response.success)
    {
        StartCoroutine(FetchUserData());
        Debug.Log("Data updated on server and game");
    }
    else
    {
        Debug.LogError("Failed to update score: " + response.message);
    }
}

public IEnumerator UpdateMission(string missionTitle, int reward, System.Action onSuccess = null)
{
    userId = userData.id;
        if (userId == 0)
            {
                userId = userData.userId;
            }
        Debug.Log("sessionToken on update score: " + sessionToken);
        Debug.Log($"missionTitle: {missionTitle}");
        Debug.Log($"reward: {reward}");

        UpdateMissionUser requestData = new()
        {
            userId = userId,
            reward = reward,
            missionTitle = missionTitle,
            sessionToken = sessionToken
        };

        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log("Sending JSON Data to Server: " + jsonData);
        if (string.IsNullOrEmpty(jsonData))
        {
            Debug.LogError("JSON data is null or empty.");
            yield break;
        }

        //UnityWebRequest www = new("https://base-maze.vercel.app/api/update-mission-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/update-mission-user", UnityWebRequest.kHttpVerbPOST);
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
        www.uploadHandler = new UploadHandlerRaw(jsonToSend);
        www.SetRequestHeader("Content-Type", "application/json");
        www.downloadHandler = new DownloadHandlerBuffer();

        //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/update-mission-user");
        Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/update-mission-user");
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error updating mission: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("Server Response: " + jsonResponse);
            HandleUpdateMissionsResponse(jsonResponse);

            // Notify MissionUI of success
            onSuccess?.Invoke();
        }
}

public IEnumerator UpdateReferral(long referralId, System.Action onSuccess = null)
{
    userId = userData.id;
        if (userId == 0)
            {
                userId = userData.userId;
            }
        Debug.Log($"referralId: {referralId}");

        UpdateReferralUser requestData = new()
        {
            userId = userId,
            referralId = referralId
        };

        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log("Sending JSON Data to Server: " + jsonData);
        if (string.IsNullOrEmpty(jsonData))
        {
            Debug.LogError("JSON data is null or empty.");
            yield break;
        }

        //UnityWebRequest www = new("https://base-maze.vercel.app/api/claimReferralReward-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/claimReferralReward-user", UnityWebRequest.kHttpVerbPOST);
        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
        www.uploadHandler = new UploadHandlerRaw(jsonToSend);
        www.SetRequestHeader("Content-Type", "application/json");
        www.downloadHandler = new DownloadHandlerBuffer();

        //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/claimReferralReward-user");
        Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/claimReferralReward-user");
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error updating referrals: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("Server Response: " + jsonResponse);
            HandleUpdateReferralsResponse(jsonResponse);

            // Notify MissionUI of success
            onSuccess?.Invoke();
        }
}




public IEnumerator SpeedBoosterPurchase(float price,int duration, float tonPrice)
{
    userId = userData.id;
        if (userId == 0)
            {
                userId = userData.userId;
            }
        Debug.Log("userId: " + userId);
        Debug.Log($"Booster price: {price}");
        Debug.Log($"Booster duration: {duration}");
        price = (float)Math.Round(price, 2);
        SpeedPurchaseUser requestData = new()
        {
            userId = userId,
            price = price,
            duration = duration,
            tonPrice = tonPrice
        };
        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log("Sending JSON Data to Server: " + jsonData);
        //UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-speedBooster-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-speedBooster-user", UnityWebRequest.kHttpVerbPOST);

        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
        www.uploadHandler = new UploadHandlerRaw(jsonToSend);
        www.SetRequestHeader("Content-Type", "application/json");
        www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-speedBooster-user");
        Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-speedBooster-user");
        yield return www.SendWebRequest();
        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error updating level progress: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("Server Response: " + jsonResponse);
            HandleSpeedBoosterPurchaseResponse(jsonResponse);
        }
}

public IEnumerator GhostBoosterPurchase(float price,int duration, float tonPrice)
{
    userId = userData.id;
        if (userId == 0)
            {
                userId = userData.userId;
            }
        Debug.Log("userId: " + userId);
        
        Debug.Log($"Booster duration: {duration}");
        price = (float)Math.Round(price, 2);
        Debug.Log($"Booster price: {price}");
        SpeedPurchaseUser requestData = new()
        {
            userId = userId,
            price = price,
            duration = duration,
            tonPrice = tonPrice
        };
        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log("Sending JSON Data to Server: " + jsonData);
        if (string.IsNullOrEmpty(jsonData))
        {
            Debug.LogError("JSON data is null or empty.");
            yield break;
        }
        //UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-ghostBooster-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-ghostBooster-user", UnityWebRequest.kHttpVerbPOST);

        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
        www.uploadHandler = new UploadHandlerRaw(jsonToSend);
        www.SetRequestHeader("Content-Type", "application/json");
        www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-ghostBooster-user");
        Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-ghostBooster-user");
        yield return www.SendWebRequest();
        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error updating ghostBooster: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("Server Response: " + jsonResponse);

            HandleGhostBoosterPurchaseResponse(jsonResponse);
        }
}

public IEnumerator CoinBoosterPurchase(float price,int duration, float tonPrice)
{
    userId = userData.id;
        if (userId == 0)
            {
                userId = userData.userId;
            }
        Debug.Log("userId: " + userId);
        Debug.Log($"Booster price: {price}");
        Debug.Log($"Booster duration: {duration}");
        price = (float)Math.Round(price, 2);
        SpeedPurchaseUser requestData = new()
        {
            userId = userId,
            price = price,
            duration = duration,
            tonPrice = tonPrice	
        };
        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log("Sending JSON Data to Server: " + jsonData);

        //UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-coinBooster-user", UnityWebRequest.kHttpVerbPOST);
        UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-coinBooster-user", UnityWebRequest.kHttpVerbPOST);

        byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
        www.uploadHandler = new UploadHandlerRaw(jsonToSend);
        www.SetRequestHeader("Content-Type", "application/json");
        www.downloadHandler = new DownloadHandlerBuffer();
        //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-coinBooster-user");
        Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-coinBooster-user");
        yield return www.SendWebRequest();
        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error updating level progress: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("Server Response: " + jsonResponse);

            HandleCoinBoosterPurchaseResponse(jsonResponse);
        }
}

    /* public IEnumerator BalanceBoosterPurchase(float price, long balanceAmount)
    {
        if (string.IsNullOrEmpty(adminSessionToken)){
            userId = userData.id;
            if (userId == 0)
                {
                    userId = userData.userId;
                }
            Debug.Log("userId: " + userId);
            Debug.Log($"Booster price: {price}");
            price = (float)Math.Round(price, 2);
            BalancePurchaseUser requestData = new()
            {
                userId = userId,
                price = price,
                balanceAmount = balanceAmount
            };
            string jsonData = JsonUtility.ToJson(requestData);
            Debug.Log("Sending JSON Data to Server: " + jsonData);

            UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-coinBooster-user", UnityWebRequest.kHttpVerbPOST);
            ////UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-balanceBooster-user", UnityWebRequest.kHttpVerbPOST);

            byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
            www.uploadHandler = new UploadHandlerRaw(jsonToSend);
            www.SetRequestHeader("Content-Type", "application/json");
            www.downloadHandler = new DownloadHandlerBuffer();
            Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-coinBooster-user");
            //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-balanceBooster-user");
            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Error updating balance purchase: " + www.error);
            }
            else
            {
                string jsonResponse = www.downloadHandler.text;
                Debug.Log("Server Response: " + jsonResponse);

                HandleBoosterPurchaseResponse(jsonResponse);
            }
        } else {
            Debug.Log("Session Token: " + adminSessionToken);
            Debug.Log($"Booster price: {price}");

            price = (float)Math.Round(price, 2);
            SpeedPurchaseAdmin requestData = new()
            {
                adminSessionToken = adminSessionToken,
                price = price,
            };
            string jsonData = JsonUtility.ToJson(requestData);
            Debug.Log("Sending JSON Data to Server: " + jsonData);
            if (string.IsNullOrEmpty(jsonData))
            {
                Debug.LogError("JSON data is null or empty.");
                yield break;
            }
            UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-coinBooster-admin", UnityWebRequest.kHttpVerbPOST);
            ////UnityWebRequest www = new("https://base-maze.vercel.app/api/buy-coinBooster-admin", UnityWebRequest.kHttpVerbPOST);

            byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
            www.uploadHandler = new UploadHandlerRaw(jsonToSend);
            www.SetRequestHeader("Content-Type", "application/json");
            www.downloadHandler = new DownloadHandlerBuffer();
            Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-coinBooster-admin");
            //Debug.Log("Sending POST request to: https://base-maze.vercel.app/api/buy-coinBooster-admin");
            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Error updating level progress: " + www.error);
            }
            else
            {
                string jsonResponse = www.downloadHandler.text;
                Debug.Log("Server Response: " + jsonResponse);

                HandleBoosterPurchaseResponse(jsonResponse);
            }
        }

    } */

    private void HandleSpeedBoosterPurchaseResponse(string jsonResponse)
    {
        Debug.Log("Handling response: " + jsonResponse);
        ServerResponse response = JsonUtility.FromJson<ServerResponse>(jsonResponse);
        if (response.success)
        {
            StartCoroutine(FetchUserData());
                var speedMgr = FindFirstObjectByType<SpeedBoostersManager>();
                if (speedMgr != null)
                {
                    speedMgr.DisableAllPurchaseButtons();
                }
                else
                {
                    Debug.LogWarning("SpeedBoostersManager not found in scene!");
                }
            Debug.Log("Data updated on server and game");
        }
        else
        {
            Debug.LogError("Failed to update speed booster purchase: " + response.message);
        }
    }
    
    private void HandleCoinBoosterPurchaseResponse(string jsonResponse)
    {
        Debug.Log("Handling response: " + jsonResponse);
        ServerResponse response = JsonUtility.FromJson<ServerResponse>(jsonResponse);
        if (response.success)
        {
            StartCoroutine(FetchUserData());
                var coinMgr = FindFirstObjectByType<CoinBoostersManager>();
                if (coinMgr != null)
                {
                    coinMgr.DisableAllPurchaseButtons();
                }
                else
                {
                    Debug.LogWarning("SpeedBoostersManager not found in scene!");
                }
            Debug.Log("Data updated on server and game");
        }
        else
        {
            Debug.LogError("Failed to update speed booster purchase: " + response.message);
        }
    }

private void HandleGhostBoosterPurchaseResponse(string jsonResponse)
    {
        Debug.Log("Handling response: " + jsonResponse);
        ServerResponse response = JsonUtility.FromJson<ServerResponse>(jsonResponse);
        if (response.success)
        {
            StartCoroutine(FetchUserData());
                var ghostMgr = FindFirstObjectByType<GhostBoostersManager>();
                if (ghostMgr != null)
                {
                    ghostMgr.DisableAllPurchaseButtons();
                }
                else
                {
                    Debug.LogWarning("SpeedBoostersManager not found in scene!");
                }
            Debug.Log("Data updated on server and game");
        }
        else
        {
            Debug.LogError("Failed to update speed booster purchase: " + response.message);
        }
    }

    public void UpdateLevelProgress(LevelProgress updatedLevel)
    {
        Debug.Log("SENDING DATA TO THE SERVER!!!");
        StartCoroutine(UpdateLevelProgressOnServer(updatedLevel));
    }



 public Skins[] GetColouredSkins()
{
    return skins;
}   
    
    public int GetLevel()
{
    Debug.Log($"requesting level {level}");
    return level;
}
    public int GetBalance()
{
    return balance;
}
    public string GetPreferredWallet()
{
    return preferredWallet;
}

public string GetWalletAddress()
{
    return walletAddress;
}

public Booster[] GetSpeedBoosters()
    {
        return userData != null ? userData.speedBoosters : null;
    }
public Booster[] GetGhostBoosters()
    {
        return userData != null ? userData.ghostBoosters : null;
    }
public Booster[] GetCoinBoosters()
    {
        return userData != null ? userData.coinBoosters : null;
    }
    

public UserData GetUserData()
{
    return userData;
}

public int GetDailyLogins()
    {
        return dailyLogins;
    }




public void LoadScene(string sceneName)
    {
        Debug.Log("Switching to scene: " + sceneName);
        if (SceneManager.GetActiveScene().name != sceneName) 
        {
            SceneManager.LoadScene(sceneName);
        }
    }

}


[System.Serializable]
public class SessionData
{
    public bool success;
    public UserData userData;
}

[System.Serializable]
public class UserData
{
    public long id;
    public long userId;
    public long referrerId;
    public string firstName;
    public string lastName;
    public string userName;
    public string walletAddress;
    public string profilePhoto;
    public string referralLink;
    public string preferredWallet;
    public int balance; 
    public int tormentorKillings; 
    public int level;
    public string lastClaim;
    public string claimingDate;
    public string sessionToken;
    public int dailyLogins;
    public int skinSelected;
    public int pelletsEaten;
    public int powerPelletsEaten;
    public int ghostsEaten;
    public bool canClaim = false;
     
    //public RewardProgress[] rewardProgress; 
    public Skins[] skins; 
    public Booster[] speedBoosters;
    public Booster[] ghostBoosters;
    public Booster[] coinBoosters;
    public Referrals[] referrals;
}

[System.Serializable]
public class UserResponse
{
    public bool success;
    public UserData userData;
}

[System.Serializable]
public class RewardProgress
{
    public string title;
    public int reward;
    public int milestone;
    public bool isClaimed;
}
[System.Serializable]
public class LevelProgress
{
    public int id;//levelNumber;
    public bool isU;
    public bool isC;
}

[System.Serializable]
public class Booster
{
    public int duration;
    public float price;
    public float tonPrice;
    public string validTo;
    public long boughtOn;
}

[System.Serializable]
public class UpdateReferralResponse
{
    public bool success;
    public string message;
    public int reward;
}

[System.Serializable]
public class UpdateLoginsResponse
{
    public bool success;
    public string message;
    public int reward;
}

[System.Serializable]
public class UpdateSkinUser
{
    public long userId;
    public float skinSelected;
}

[System.Serializable]
public class UpdateLoginsRequest
{
    public long userId;
    public float balance;
    public int dailyLogins;
    public string sessionToken;  
}

[System.Serializable]
public class UpdateWalletUser
{
    public long userId;
    public string preferredWallet;
}

[System.Serializable]
public class UpdateWalletAddressUser
{
    public long userId;
    public string walletAddress;
}



[System.Serializable]
public class BalancePurchaseUser
{
    public long userId;  
    public float price;  
    public long balanceAmount;
}


[System.Serializable]
public class SpeedPurchaseUser
{
    public long userId;  
    public float price;  
    public float tonPrice;  
    public int duration;
}


[System.Serializable]
public class SkinPurchaseUser
{
    public long userId;  
    public int skinId;  
    public int balance;
}

[System.Serializable]
public class BalanceServerResponse
{
    public bool success;  
    public string message; 
    public int newBalance;
}
[System.Serializable]
public class ServerResponse
{
    public bool success;  
    public string message; 
}

[System.Serializable]
public class UpdateLevelUser
{
    public long userId;  
    public int id;//levelNumber;     
    public bool isU;  
}


[System.Serializable]
public class UpdateScoreUser
{
    public long userId;  
    public long score;   
    public int pelletsEaten;
    public int powerPelletsEaten;
    public int ghostsEaten;
    public string sessionToken;
}

[System.Serializable]
public class UpdateReferralUser
{
    public long userId; 
    public long referralId; 
}

[System.Serializable]
public class UpdateMissionUser
{
    public long userId;  
    public int reward;
    public string missionTitle;
    public string sessionToken;
}


[System.Serializable]
public class Skins
{
    public string skinName;
    public bool isPurchased;
    public bool inUse;
    public string tag;
    public int price;
    public int id;
}

[System.Serializable]
public class ResponseWrapper
{
    public bool success; 
    public User user; 
    public string referralCode; 
}

[System.Serializable]
public class UserWrapper
{
    public NewUser user; // Match the "user" key in JSON
    public long referralCode;
    public string referrerUserName;
}

[System.Serializable]
public class NewUser
{
    public long id;
    public string first_name;
    public string last_name;
    public string username;
    public string language_code;
    public bool allows_write_to_pm;
    public string photo_url;
}


