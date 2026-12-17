using System;
using System.Threading.Tasks;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UnityConsent;

public class AnalyticsConsentManager : MonoBehaviour
{
    public static AnalyticsConsentManager Instance { get; private set; }

    [Header("Consent UI")]
    [SerializeField] private GameObject consentPanel;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button declineButton;

    private const string ConsentPrefKey = "AnalyticsConsentStatus"; // -1 = unset, 0 = declined, 1 = accepted
    public bool IsCollectionEnabled { get; private set; } = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private async void Start()
    {
        if (acceptButton != null) acceptButton.onClick.AddListener(OnAcceptConsent);
        if (declineButton != null) declineButton.onClick.AddListener(OnDeclineConsent);

        await InitializeAnalyticsAsync();
    }

    private async Task InitializeAnalyticsAsync()
    {
        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            int savedConsent = PlayerPrefs.GetInt(ConsentPrefKey, -1);

            if (savedConsent == 1)
            {
                EnableDataCollection();
                if (consentPanel != null) consentPanel.SetActive(false);
            }
            else if (savedConsent == 0)
            {
                DisableDataCollection();
                if (consentPanel != null) consentPanel.SetActive(false);
            }
            else
            {
                // First time launching: ask the player for permission
                if (consentPanel != null) consentPanel.SetActive(true);

                ShowCursor();
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AnalyticsConsent] Failed to initialize Unity Services: {ex.Message}");
        }
    }

    public void OnAcceptConsent()
    {
        PlayerPrefs.SetInt(ConsentPrefKey, 1);
        PlayerPrefs.Save();
        EnableDataCollection();

        if (consentPanel != null) consentPanel.SetActive(false);

        HideCursor();
    }

    public void OnDeclineConsent()
    {
        PlayerPrefs.SetInt(ConsentPrefKey, 0);
        PlayerPrefs.Save();
        DisableDataCollection();

        if (consentPanel != null) consentPanel.SetActive(false);

        HideCursor();
    }

    public void RevokeConsent()
    {
        OnDeclineConsent();
        Debug.Log("[AnalyticsConsent] User revoked analytics consent.");
    }

    private void EnableDataCollection()
    {
        ConsentState consentState = EndUserConsent.GetConsentState();
        consentState.AnalyticsIntent = ConsentStatus.Granted;
        EndUserConsent.SetConsentState(consentState);

        IsCollectionEnabled = true;
        Debug.Log("[AnalyticsConsent] Data collection started.");
    }

    private void DisableDataCollection()
    {
        ConsentState consentState = EndUserConsent.GetConsentState();
        consentState.AnalyticsIntent = ConsentStatus.Denied;
        EndUserConsent.SetConsentState(consentState);

        IsCollectionEnabled = false;
        Debug.Log("[AnalyticsConsent] Data collection stopped.");
    }

    private void ShowCursor()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void HideCursor()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }
}