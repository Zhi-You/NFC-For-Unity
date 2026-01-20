using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WriteAndReadToNFC : MonoBehaviour
{
    private AndroidJavaObject nfcPlugin;
    private AndroidJavaObject currentActivity;
    private AndroidJavaObject intent;

    public Text informationText;
    public TMP_Dropdown floramiTypeDropdown;
    public Button writeButton;

    void Start()
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

            nfcPlugin = new AndroidJavaObject("com.nest.NFCReader.NFCPlugin", currentActivity);

            EnableNFC(true);

            EnableWriteButton(false); // Initially disable the write button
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
                informationText.text = "Scan NFC tag...";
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

                if (!string.IsNullOrEmpty(tagId))
                {
                    informationText.text = "Tag Data: " + ndefData;

                    EnableWriteButton(true); // Activate write button in UI

                    // Clear the intent to prevent re-processing
                    AndroidJavaObject newIntent = new AndroidJavaObject("android.content.Intent");
                    currentActivity.Call("setIntent", newIntent);
                }
            }
        }
        catch (System.Exception ex)
        {
            informationText.text = "Error checking for NFC tag: " + ex.Message;
        }
    }

    public void WriteToTag()
    {
        if (currentActivity == null) return;

        if (intent == null)
        {
            informationText.text = "No active NFC tag detected. Please scan a tag first.";
            return;
        }

        if (nfcPlugin != null)
        {
            // Get the selected type from the dropdown
            string selectedType = floramiTypeDropdown.options[floramiTypeDropdown.value].text;

            // Generate a unique identifier (UUID)
            string uuid = Guid.NewGuid().ToString("N"); // "N" format removes hyphens

            // Create unique floramis nfc tag data in the format of "FOCUS_FLORAMI_<type>_<uuid>"
            string data = "FOCUS_FLORAMI_" + selectedType + "_" + uuid;

            bool writeSuccess = nfcPlugin.Call<bool>("writeNdefData", intent, data);
            if (writeSuccess)
            {
                informationText.text = "Successfully written: " + data;
            }
            else
            {
                informationText.text = "Failed to write data to NFC tag.";
            }

            // // Clear the intent after writing
            // Invoke("ClearIntent", 3f);
            // intent = null; // Reset intent to null to avoid reprocessing

            EnableWriteButton(false); // Deactivate write button in UI
        }
    }

    private void EnableWriteButton(bool enable)
    {
        // Reference your UI button here
        writeButton.interactable = enable;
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
}