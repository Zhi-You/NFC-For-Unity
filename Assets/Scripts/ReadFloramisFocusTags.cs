using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class FloramiSpriteEntry
{
    public FocusFloramiType floramiType;
    public Sprite sprite;
}

public enum FocusFloramiType
{
    OCEAN_A,
    JUNGLE_A,
    CITY_A,
    ARCTIC_A,
    DESERT_A,
    SPACE_A,
    OCEAN_B,
    JUNGLE_B,
    CITY_B,
    ARCTIC_B,
    DESERT_B,
    SPACE_B
}

public class ReadFloramisFocusTags : MonoBehaviour
{
    private AndroidJavaObject nfcPlugin;
    private AndroidJavaObject currentActivity;
    private AndroidJavaObject intent;


    [Header("Florami Sprite Mapping")]
    [SerializeField] private Sprite placeholderSprite;
    [SerializeField]
    private List<FloramiSpriteEntry> floramiSprites = new();
    private Dictionary<FocusFloramiType, Sprite> spriteLookup;

    [Header("UI Elements")]
    [SerializeField] private Text floramiTypeText;
    [SerializeField] private Image floramiImage;
    [SerializeField] private Text uuidText;

    [SerializeField] private AudioSource scanSoundEffect;
    [SerializeField] private AudioSource failSoundEffect;

    [SerializeField] private float cooldownDuration = 0.5f;

    const string PREFIX = "FOCUS_FLORAMI_";
    private bool onCooldown = false;

    void Start()
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

            nfcPlugin = new AndroidJavaObject("com.nest.NFCReader.NFCPlugin", currentActivity);

            BuildDictionaryOfSprites();
            EnableNFC(true);
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            if (paused)
            {
                EnableNFC(false);
            }
            else
            {
                EnableNFC(true);
            }
        }
    }

    void OnDestroy()
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            EnableNFC(false);
        }
    }

    void Update()
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            CheckForNFCTag();
        }
    }

    void EnableNFC(bool enable)
    {
        if (nfcPlugin != null)
        {
            if (enable)
            {
                nfcPlugin.Call("enableForegroundDispatch");
                floramiTypeText.text = "Scan NFC tag...";
                floramiImage.sprite = placeholderSprite;
                uuidText.text = "";
            }
            else
            {
                nfcPlugin.Call("disableForegroundDispatch");
            }
        }
    }

    void CheckForNFCTag()
    {
        if (currentActivity == null) return;

        if (onCooldown) return;

        try
        {
            // Get current intent
            intent = currentActivity.Call<AndroidJavaObject>("getIntent");
            string action = intent.Call<string>("getAction");

            // Check if this is an NFC intent
            if (action == "android.nfc.action.TECH_DISCOVERED" ||
                action == "android.nfc.action.TAG_DISCOVERED" ||
                action == "android.nfc.action.NDEF_DISCOVERED")
            {
                // Get tag ID through our plugin
                string tagId = nfcPlugin.Call<string>("getTagId", intent);
                string ndefData = nfcPlugin.Call<string>("readNdefData", intent);

                if (string.IsNullOrEmpty(ndefData))
                    return;

                Debug.Log("NDEF Data: " + ndefData);

                // As we cant assume NFC payload starts with our prefix, we need to find it first
                int prefixIndex = ndefData.IndexOf(PREFIX, StringComparison.Ordinal);

                // Display error message if NFC tag does not contain Focus Florami data 
                if (prefixIndex < 0)
                {
                    InvalidScan("Error: Not a Focus Florami figure");
                    return;
                }

                // Extract only the Florami payload
                string floramiPayload = ndefData.Substring(prefixIndex);

                // Remove prefix to process remaining data
                string payload = floramiPayload.Substring(PREFIX.Length);

                // Split remaining parts
                string[] parts = payload.Split('_');

                if (parts.Length < 2)
                {
                    InvalidScan("Error: Invalid Florami tag format");
                    return;
                }

                // Florami Type = everything before UUID
                string floramiType = string.Join("_", parts, 0, parts.Length - 1);

                if (TryParseFloramiType(floramiType, out FocusFloramiType type))
                {
                    // Update UI with Florami info
                    floramiImage.sprite = GetSprite(type);
                    uuidText.text = parts[parts.Length - 1];        // UUID is always the last part

                    // Display a found text first before transitioning to the type after a short delay
                    // This allows the user to see feedback that a Florami was found - especially if consequent scans are of the same type
                    floramiTypeText.text = "Scanned!";
                    StartCoroutine(DisplayFloramiTypeAfterDelay(type));

                    // Play scan sound effect to feedback successful scan
                    PlaySound(scanSoundEffect);

                    ClearIntent();
                }
                else
                {
                    InvalidScan("Error: Unknown Florami type");
                }
            }
        }
        catch (Exception ex)
        {
            floramiTypeText.text = "Error checking for NFC tag: " + ex.Message;
        }
    }

    private void InvalidScan(string errorMsg)
    {
        floramiTypeText.text = errorMsg;
        uuidText.text = "";
        floramiImage.sprite = placeholderSprite;

        // Play fail sound effect to feedback unsuccessful scan
        PlaySound(failSoundEffect);

        // Clear the intent to allow re-scanning
        ClearIntent();
    }

    private IEnumerator DisplayFloramiTypeAfterDelay(FocusFloramiType type)
    {
        onCooldown = true;      // prevent overlapping coroutines
        yield return new WaitForSeconds(cooldownDuration);

        onCooldown = false;
        floramiTypeText.text = type.ToString();
    }

    private bool TryParseFloramiType(string typeString, out FocusFloramiType type)
    {
        return Enum.TryParse(typeString, ignoreCase: false, out type);
    }

    private void BuildDictionaryOfSprites()
    {
        spriteLookup = new Dictionary<FocusFloramiType, Sprite>();
        foreach (FloramiSpriteEntry entry in floramiSprites)
        {
            if (!spriteLookup.ContainsKey(entry.floramiType))
            {
                spriteLookup.Add(entry.floramiType, entry.sprite);
            }
            else
            {
                Debug.LogWarning($"Duplicate entry for Florami type {entry.floramiType} in floramiSprites list.");
            }
        }
    }

    private Sprite GetSprite(FocusFloramiType type)
    {
        if (spriteLookup.TryGetValue(type, out var sprite))
            return sprite;

        Debug.LogWarning($"No sprite found for {type}");
        return null;
    }

    private void PlaySound(AudioSource audioSource)
    {
        if (audioSource != null)
        {
            audioSource.Play();
        }
    }

    private void ClearIntent()
    {
        if (currentActivity != null)
        {
            // Clear the intent to prevent re-processing
            AndroidJavaObject newIntent = new AndroidJavaObject("android.content.Intent");
            currentActivity.Call("setIntent", newIntent);
        }
    }

    // !note: to use this, click on the 3 dots on the top right corner of ReadFloramisFocusTags component in the inspector and select "Auto Populate Missing Floramis"
#if UNITY_EDITOR
    [ContextMenu("Auto Populate Missing Floramis")]
    void AutoPopulate()
    {
        foreach (FocusFloramiType type in System.Enum.GetValues(typeof(FocusFloramiType)))
        {
            if (!floramiSprites.Exists(e => e.floramiType == type))
            {
                floramiSprites.Add(new FloramiSpriteEntry { floramiType = type });
            }
        }
    }
#endif
}