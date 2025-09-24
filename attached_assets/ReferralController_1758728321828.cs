using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Runtime.InteropServices;

public class ReferralController : MonoBehaviour
{
    public TMP_Text referralLinkText;
    public TMP_Text linkCopiedText;
    public GameObject referrerPanel;
    public GameObject referralPanel;
    public GameObject referralPrefab;
    private long referrerId;
    public TMP_Text referrerNameText;
    public TMP_Text referralsCountText;
    public TMP_Text referralsCountTextUser;
    public TMP_Text refBonusText;
    private long userId;
    public CoinManager coinManager;
    private Referrals[] currentReferrals;
    private int referralsCount;
    private int referralBonus;

    private const string serverURL = "https://base-maze.vercel.app/api/checkReferrer";
    private const string serverURLTwo = "https://base-maze.vercel.app/api/checkReferrals";

    #if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void ShareOnTelegram(string referralLink);
    #endif

    private void Start()
    {
        if (SessionManager.Instance == null)
    {
        Debug.LogError("SessionManager.Instance is NULL.");
        return;
    }

    UserData userData = SessionManager.Instance.GetUserData();

    if (userData == null)
    {
        Debug.LogError("UserData is NULL.");
        return;
    }

    referralLinkText.text = userData.referralLink;
    Debug.LogWarning("referralLinkText: " + userData.referralLink);
    referrerId = userData.referrerId;

    Debug.Log("referrerId: " + referrerId);
        userId = userData.id;
        if(userId == 0){
           userId = userData.userId; 
        }
        StartCoroutine(CheckReferrals(userId));
        Debug.Log("referrerId: " + referrerId);
        Debug.Log("userId: " + userId);

        if (referrerId != 0)
        {
            StartCoroutine(CheckReferrer(referrerId));
        }
        else
        {
            referrerPanel.SetActive(false);
        }
    }

    private IEnumerator CheckReferrer(long telegramUserId)
    {
        string url = $"{serverURL}?telegramUserId={telegramUserId}";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string jsonResponse = request.downloadHandler.text;
                Debug.Log("Referrer Response: " + jsonResponse);

                ReferrerResponse response = JsonUtility.FromJson<ReferrerResponse>(jsonResponse);

                if (response.success && response.exists)
                {
                    UpdateReferrerUI(response);
                }
                else
                {
                    referrerPanel.SetActive(false);
                }
            }
            else
            {
                Debug.LogError("Error fetching referrer data: " + request.error);
                referrerPanel.SetActive(false);
            }
        }
    }

    private int GetClaimedReferralCount()
{
    if (currentReferrals == null) return 0;

    int claimedCount = 0;
    foreach (var referral in currentReferrals)
    {
        if (referral.isClaimed)
        {
            claimedCount++;
        }
    }
    return claimedCount;
}

    private IEnumerator CheckReferrals(long telegramUserId)
    {
        string url = $"{serverURLTwo}?telegramUserId={telegramUserId}";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string jsonResponse = request.downloadHandler.text;
                Debug.Log("Referrals Response: " + jsonResponse);

                ReferralsResponse response = JsonUtility.FromJson<ReferralsResponse>(jsonResponse);

                if (response.success)
                {
                    UpdateReferralsUI(response);
                    int claimed = GetClaimedReferralCount();
                    Debug.Log("Claimed referrals count: " + claimed);
                    referralsCount = claimed;
                    referralBonus = claimed * 25000;
                    referralsCountTextUser.text = claimed.ToString();
                    refBonusText.text = (claimed * 25000).ToString() + " PCTN";
                }
                else
                {
                    referralPanel.SetActive(false);
                }
            }
            else
            {
                Debug.LogError("Error fetching referrer data: " + request.error);
                referrerPanel.SetActive(false);
            }
        }
    }

    private void UpdateReferralsUI(ReferralsResponse response)
{
    currentReferrals = response.referrals;

    foreach (Transform child in referralPanel.transform)
    {
        Destroy(child.gameObject);
    }

    referralPanel.SetActive(true);

    foreach (Referrals referral in response.referrals)
    {
        GameObject referralItem = Instantiate(referralPrefab, referralPanel.transform);

        TMP_Text userNameText = referralItem.transform.Find("Username").GetComponent<TMP_Text>();
        TMP_Text levelsClearedText = referralItem.transform.Find("LevelsClearedText").GetComponent<TMP_Text>();
        Image profileImage = referralItem.transform.Find("Holder/ProfileImage").GetComponent<Image>();
        Button claimButton = referralItem.transform.Find("ClaimButton").GetComponent<Button>();
        TMP_Text claimButtonText = claimButton.GetComponentInChildren<TMP_Text>();

        if (userNameText != null)
        {
            userNameText.text = referral.referralUserName;
        }

        if (levelsClearedText != null)
        {
            levelsClearedText.text = referral.levelsCleared.ToString();
        }

        // ✅ Handle claim button states
        if (referral.isClaimed)
        {
            claimButton.interactable = false;
            claimButtonText.text = "Claimed";
        }
        else if (referral.levelsCleared >= 5)
        {
            claimButton.interactable = true;
            claimButtonText.text = "Claim";

            long capturedId = referral.referralId;
            claimButton.onClick.AddListener(() => OnClaimReward(capturedId, claimButton, claimButtonText));
        }
        else
        {
            claimButton.interactable = false;
            claimButtonText.text = "Locked";
        }

        if (profileImage != null)
        {
            StartCoroutine(LoadProfileImage(referral.referralPhotoURL, profileImage));
        }
        else
        {
            Debug.LogError("ProfileImage Component not found in Referral Prefab.");
        }
    }
}


    private void OnClaimReward(long referralId, Button claimButton, TMP_Text claimButtonText)
{
    Debug.Log("Claiming reward for referral ID: " + referralId);

    StartCoroutine(SessionManager.Instance.UpdateReferral(referralId, () =>
    {
        // ✅ Disable the button
        claimButton.interactable = false;
        referralsCount++;
        referralBonus += 25000;
        refBonusText.text = referralBonus.ToString() + " PCTN";
        referralsCountTextUser.text = referralsCount.ToString();
        // ✅ Update its text
        if (claimButtonText != null)
        {
            claimButtonText.text = "Claimed";
        }
    }));
}



    private void UpdateReferrerUI(ReferrerResponse response)
    {
        referrerPanel.SetActive(true);
        referrerNameText.text = response.userName;
        referralsCountText.text = response.referralsCount.ToString();
        Image profileImage = referrerPanel.transform.Find("Holder/ProfileImage").GetComponent<Image>();

        if (profileImage != null)
        {
            StartCoroutine(LoadProfileImage(response.profilePhoto, profileImage));
        }
        else
        {
            Debug.LogError("ProfileImage component not found inside Holder.");
        }
    }

    public void OnCopy()
    {
        GUIUtility.systemCopyBuffer = referralLinkText.text;
        linkCopiedText.text = "Link copied to clipboard!";
        Debug.Log("Referral link copied: " + referralLinkText.text);

        StartCoroutine(RemoveLinkCopiedText());
    }

    private IEnumerator RemoveLinkCopiedText()
    {
        yield return new WaitForSeconds(3f); 
        linkCopiedText.text = ""; 
    }
    
    private IEnumerator LoadProfileImage(string imageUrl, Image imageComponent)
{
    Debug.Log("Profile image URL: " + imageUrl);

    using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl))
    {
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Failed to load profile image: " + request.error);
            Debug.LogError("Response Code: " + request.responseCode);
        }
        else
        {
            Texture2D texture = ((DownloadHandlerTexture)request.downloadHandler).texture;

            if (texture == null)
            {
                Debug.LogError("Downloaded texture is null.");
                yield break;
            }

            if (imageComponent == null)
            {
                Debug.LogError("Image component is NULL. Check UI hierarchy.");
                yield break;
            }

            imageComponent.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            imageComponent.preserveAspect = true;
            imageComponent.color = Color.white; // Ensure visibility
            Debug.Log("Profile image successfully loaded.");
        }
    }
}


    public void ShareReferralLink()
    {
        UserData userData = SessionManager.Instance.GetUserData();
        string referralLink = userData.referralLink;

        Debug.Log("Sharing Referral Link: " + referralLink);

        #if UNITY_WEBGL && !UNITY_EDITOR
            ShareOnTelegram(referralLink); // Corrected call
        #else
            Debug.Log("Sharing only works in WebGL mode.");
        #endif
    }
}

[System.Serializable]
public class ReferrerResponse
{
    public bool success;
    public bool exists;
    public string userName;
    public string profilePhoto;
    public int referralsCount;
    public Referrals[] referrals;
    
}

[System.Serializable]
public class ReferralsResponse
{
    public bool success;
    public Referrals[] referrals;
    
}

[System.Serializable]
public class Referrals
{
    public long referralId;
    public string referralUserName;
    public string referralPhotoURL;
    public int levelsCleared; 
    public bool isClaimed;
}
