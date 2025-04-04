using System.Collections;
using System.Collections.Generic;
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public class NFCOnDemand : MonoBehaviour
{

    public string tagID;
    public Text tag_output_text;
    public Text type_text;
    public Text debug_text;
    public bool tagFound = false;

    private AndroidJavaObject mActivity;
    private AndroidJavaObject mIntent;
    private string sAction;

    private bool isNfcEnabled = false;

    void Start()
    {
        tag_output_text.text = "Scan a NFC tag to make the cube disappear...";
        EnableNFC(true);
    }

    // void OnApplicationPause(bool pauseStatus)
    // {
    //     if (Application.platform == RuntimePlatform.Android)
    //     {
    //         if (pauseStatus)
    //         {
    //             // App is pausing (equivalent to onPause)
    //             EnableNFC(false);
    //         }
    //         else
    //         {
    //             // App is resuming (equivalent to onResume)
    //             EnableNFC(true);
    //         }
    //     }
    // }


    // bool IsNfcEnabled()
    // {
    //     if (Application.platform == RuntimePlatform.Android)
    //     {
    //         // useful for checking if NFC is available or turning it on/off
    //         AndroidJavaObject nfcAdapter = new AndroidJavaClass("android.nfc.NfcAdapter")
    //                                         .CallStatic<AndroidJavaObject>("getDefaultAdapter", mActivity);
    //         return nfcAdapter != null && nfcAdapter.Call<bool>("isEnabled");
    //     }
    //     return false;
    // }

    // void PromptUserToEnableNFC()
    // {
    //     if (Application.platform == RuntimePlatform.Android)
    //     {
    //         AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent",
    //             "android.provider.Settings.ACTION_NFC_SETTINGS");
    //         mActivity.Call("startActivity", intent);
    //     }
    // }


    // For Android 10 and above, enable nfc reader mode
    void EnableNFC(bool enable)
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            mActivity = new AndroidJavaClass("com.unity3d.player.UnityPlayer")
                .GetStatic<AndroidJavaObject>("currentActivity");
            AndroidJavaObject nfcAdapter = new AndroidJavaClass("android.nfc.NfcAdapter")
                .CallStatic<AndroidJavaObject>("getDefaultAdapter", mActivity);

            if (nfcAdapter != null)
            {
                if (enable)
                {
                    debug_text.text = "Enabling NFC Reader Mode";

                    // Set up a callback to handle NFC events
                    AndroidJavaRunnable callback = new AndroidJavaRunnable(() =>
                    {
                        ReadTag();
                    });

                    // Define flags (READER_NFC_A, READER_NFC_B, etc. - NFC_A is for most tags)
                    int READER_FLAGS = 0x01; // NfcAdapter.FLAG_READER_NFC_A

                    try
                    {
                        nfcAdapter.Call("enableReaderMode", mActivity, callback, READER_FLAGS, null);
                        isNfcEnabled = true;
                        debug_text.text = "NFC Reader Mode enabled";
                    }
                    catch (System.Exception ex)
                    {
                        debug_text.text = "EnableReaderMode Error: " + ex.Message;
                    }
                }
                else
                {
                    debug_text.text = "Disabling NFC Reader Mode";
                    nfcAdapter.Call("disableReaderMode", mActivity);
                    isNfcEnabled = false;
                }
            }
            else
            {
                debug_text.text = "NFC Adapter not found";
            }
        }
    }


    // ChatGPT version of Foreground Dispatch
    // void EnableNFC(bool enable)
    // {
    //     if (Application.platform == RuntimePlatform.Android)
    //     {
    //         mActivity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
    //         AndroidJavaObject nfcAdapter = new AndroidJavaClass("android.nfc.NfcAdapter")
    //                                         .CallStatic<AndroidJavaObject>("getDefaultAdapter", mActivity);

    //         if (nfcAdapter != null)
    //         {
    //             if (enable)
    //             {
    //                 debug_text.text = "Enabling NFC Foreground Dispatch";
    //                 AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent", "android.nfc.action.TECH_DISCOVERED");
    //                 intent.Call<AndroidJavaObject>("setFlags", 0x08000000); // FLAG_ACTIVITY_SINGLE_TOP

    //                 AndroidJavaObject pendingIntent = new AndroidJavaClass("android.app.PendingIntent")
    //                     .CallStatic<AndroidJavaObject>("getActivity", mActivity, 0, intent, 0);

    //                 AndroidJavaObject intentFiltersArray = new AndroidJavaObject("android.content.IntentFilter[1]");
    //                 AndroidJavaObject techListsArray = new AndroidJavaObject("java.lang.String[][]", 1);

    //                 nfcAdapter.Call("enableForegroundDispatch", mActivity, pendingIntent, intentFiltersArray, techListsArray);
    //             }
    //             else
    //             {
    //                 debug_text.text = "Disabling NFC Foreground Dispatch";
    //                 nfcAdapter.Call("disableForegroundDispatch", mActivity);
    //             }
    //         }
    //     }
    // }

    // Deepseek's version of Foreground Dispatch
    // void EnableNFC(bool enable)
    // {
    //     if (Application.platform == RuntimePlatform.Android)
    //     {
    //         mActivity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
    //         AndroidJavaObject nfcAdapter = new AndroidJavaClass("android.nfc.NfcAdapter")
    //                                         .CallStatic<AndroidJavaObject>("getDefaultAdapter", mActivity);
    //         try
    //         {
    //             if (nfcAdapter != null)
    //             {
    //                 debug_text.text = "Enabling NFC Foreground Dispatch";

    //                 // Create a PendingIntent to handle NFC intents
    //                 AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent", "android.nfc.action.TECH_DISCOVERED");
    //                 // AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent", mActivity, mActivity.GetRawClass());
    //                 intent.Call<AndroidJavaObject>("setFlags", 0x08000000); // FLAG_ACTIVITY_SINGLE_TOP

    //                 debug_text.text = "Intent created";

    //                 AndroidJavaObject pendingIntent = null;
    //                 try
    //                 {
    //                     pendingIntent = new AndroidJavaClass("android.app.PendingIntent")
    //                         .CallStatic<AndroidJavaObject>("getActivity", mActivity, 0, intent, 0x08000000); // FLAG_UPDATE_CURRENT
    //                     debug_text.text = "Pending Intent created";
    //                 }
    //                 catch (System.Exception ex)
    //                 {
    //                     debug_text.text = "PendingIntent Error: " + ex.Message;
    //                     throw; // Exit if PendingIntent creation fails
    //                 }

    //                 // Create an array of intent filters (empty in this case)
    //                 AndroidJavaObject[] intentFiltersArray = new AndroidJavaObject[0];

    //                 // // Create a tech list manually
    //                 // AndroidJavaObject techListsArray = null;
    //                 // try
    //                 // {
    //                 //     // TODO this kinda worked but is techListsArray is not a 2D array hence enableForegroundDispatch later on fails
    //                 //     // Define the NFC tech list as a string array
    //                 //     string[] techList = new string[] { "android.nfc.tech.Ndef", "android.nfc.tech.NdefFormatable" };

    //                 //     // Convert to a JNI array
    //                 //     AndroidJavaObject techListJava = new AndroidJavaObject("java.util.ArrayList");
    //                 //     foreach (string tech in techList)
    //                 //     {
    //                 //         techListJava.Call<bool>("add", tech);
    //                 //     }

    //                 //     // Create a two-dimensional array (String[][])
    //                 //     AndroidJavaObject techListsJava = new AndroidJavaObject("java.util.ArrayList");
    //                 //     techListsJava.Call<bool>("add", techListJava);

    //                 //     // Convert ArrayList to Java array
    //                 //     techListsArray = techListsJava.Call<AndroidJavaObject>("toArray");


    //                 //     // AndroidJavaObject techList = new AndroidJavaObject("java.lang.String[]", new string[] { "android.nfc.tech.Ndef", "android.nfc.tech.NdefFormatable" });
    //                 //     // techListsArray = new AndroidJavaObject("java.lang.String[][]", new AndroidJavaObject[] { techList });

    //                 //     // Load the tech list from the XML resource
    //                 //     // techListsArray = new AndroidJavaClass("android.content.res.Resources")
    //                 //     //     .Call<AndroidJavaObject>("getXml", mActivity.Call<AndroidJavaObject>("getResources"), "nfc_tech_filter");

    //                 //     debug_text.text = "Tech List created";
    //                 // }
    //                 // catch (System.Exception ex)
    //                 // {
    //                 //     debug_text.text = "Tech List Error: " + ex.Message;
    //                 //     throw; // Exit if tech list creation fails
    //                 // }

    //                 // Enable foreground dispatch
    //                 try
    //                 {
    //                     nfcAdapter.Call("enableForegroundDispatch", mActivity, pendingIntent, intentFiltersArray, null);
    //                     debug_text.text = "NFC Foreground Dispatch enabled";
    //                     isNfcEnabled = true;
    //                 }
    //                 catch (System.Exception ex)
    //                 {
    //                     debug_text.text = "Foreground Dispatch Error: " + ex.Message;
    //                     throw;
    //                 }
    //             }
    //             else
    //             {
    //                 debug_text.text = "Disabling NFC Foreground Dispatch";
    //                 nfcAdapter.Call("disableForegroundDispatch", mActivity);
    //                 isNfcEnabled = false;
    //             }
    //         }
    //         catch (System.Exception ex)
    //         {
    //             Debug.LogError("Error: " + ex.Message);
    //         }
    //     }
    // }


    // void Update()
    // {
    //     if (Application.platform == RuntimePlatform.Android && tagFound == false)
    //     {
    //         if (isNfcEnabled)
    //         {
    //             ReadTag();
    //         }
    //     }
    // }

    void ReadTag()
    {
        try
        {
            mActivity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
            mIntent = mActivity.Call<AndroidJavaObject>("getIntent");
            sAction = mIntent.Call<string>("getAction");

            if (sAction == "android.nfc.action.TECH_DISCOVERED" || sAction == "android.nfc.action.TAG_DISCOVERED")
            {
                AndroidJavaObject tag = mIntent.Call<AndroidJavaObject>("getParcelableExtra", "android.nfc.extra.TAG");
                if (tag != null)
                {
                    byte[] id = tag.Call<byte[]>("getId");
                    string text = System.Convert.ToBase64String(id);
                    tag_output_text.text = "This is your tag text: " + text;
                    Destroy(GetComponent<MeshRenderer>()); // Destroy Box when NFC ID is displayed
                    tagID = text;
                }
                else
                {
                    tag_output_text.text = "No ID found!";
                }
                tagFound = true;

                // Clear the intent to prevent duplicate reads
                // mActivity.Call("setIntent", new AndroidJavaObject("android.content.Intent"));
            }
        }
        catch (System.Exception ex)
        {
            tag_output_text.text = "Error: " + ex.Message;
        }
    }
}