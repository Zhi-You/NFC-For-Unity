using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class NFCWithPlugin : MonoBehaviour
{
    private AndroidJavaObject nfcPlugin;
    private AndroidJavaObject currentActivity;
    private AndroidJavaObject intent;

    public Text tag_output_text;
    public Text debug_text;
    public bool tagFound = false;

    void Start()
    {
        tag_output_text.text = "Scan a NFC tag to make the cube disappear...";

        if (Application.platform == RuntimePlatform.Android)
        {
            AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

            debug_text.text = "Creating NFCPlugin object";
            nfcPlugin = new AndroidJavaObject("com.nest.NFCReader.NFCPlugin", currentActivity);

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
                // Check for NFC tag that might have been scanned while app was paused
                CheckForNFCTag();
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
                debug_text.text = "NFC enabled - ready to scan";
                Debug.Log("NFC Foreground Dispatch enabled");
            }
            else
            {
                nfcPlugin.Call("disableForegroundDispatch");
                Debug.Log("NFC Foreground Dispatch disabled");
            }
        }
    }

    void CheckForNFCTag()
    {
        if (currentActivity == null) return;

        if (tagFound)
        {
            debug_text.text = "NFC tag already detected! Waiting to reset...";
            return;
        }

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

                if (!string.IsNullOrEmpty(tagId))
                {
                    tag_output_text.text = "Tag ID: " + tagId;
                    debug_text.text = "NFC tag detected!";
                    tagFound = true;

                    // Reset detection after a short delay if needed
                    StartCoroutine(ResetDetection());

                    // Clear the intent to prevent re-processing
                    AndroidJavaObject newIntent = new AndroidJavaObject("android.content.Intent");
                    currentActivity.Call("setIntent", newIntent);
                }
            }
        }
        catch (System.Exception ex)
        {
            debug_text.text = "Error: " + ex.Message;
        }
    }

    private IEnumerator ResetDetection()
    {
        yield return new WaitForSeconds(5f); // Short delay
        debug_text.text = "Ready to scan again...";
        tagFound = false; // Ready to detect next tag
    }
}