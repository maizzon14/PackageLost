using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEngine;

public class CloudSaveManager : MonoBehaviour
{
	public static CloudSaveManager Instance { get; private set; }
	private const string InventoryKey = "inventory";
	private string currentInventoryWriteLock = null;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}
		Instance = this;
		DontDestroyOnLoad(this);
	}

	#region SAVE DATA
	public async Task<bool> SaveInventoryAsync(List<NetworkItem> inventory)
	{
		try
		{
			var dataToSave = new Dictionary<string, SaveItem>
			{
				{ InventoryKey, new SaveItem(inventory, currentInventoryWriteLock) }
			};

			Dictionary<string, string> result = await CloudSaveService.Instance.Data.Player.SaveAsync(dataToSave);
			currentInventoryWriteLock = result[InventoryKey];

			Debug.Log($"Inventory saved ({inventory.Count} stacks). New writeLock: {currentInventoryWriteLock}");
			return true;
		}
		catch (CloudSaveValidationException e)
		{
			Debug.LogWarning($"WriteLock conflict or validation saving inventory: {e.Message}");
		}
		catch (CloudSaveRateLimitedException e)
		{
			Debug.LogWarning($"Rate limit reached in Cloud Save: {e.Message}");
		}
		catch (CloudSaveException e)
		{
			Debug.LogError($"Cloud save error: {e}");
		}

		return false;
	}
	#endregion

	#region LOAD DATA
	// Loads from player data and deserializes it transforming it into List<NetworkItem>
	public async Task<List<NetworkItem>> LoadInventoryAsync()
	{
		try
		{
			var results = await CloudSaveService.Instance.Data.Player.LoadAsync(
				new HashSet<string> { InventoryKey }
			);

			if (results.TryGetValue(InventoryKey, out Item item))
			{
				currentInventoryWriteLock = item.WriteLock;
				return item.Value.GetAs<List<NetworkItem>>() ?? new List<NetworkItem>();
			}
		}
		catch (Exception e)
		{
			Debug.LogError($"Error loading inventory: {e}");
		}

		return new List<NetworkItem>();
	}
    #endregion
    #region PLAYER STATS
    private const string StatsKey = "playerStats";
    private string statsWriteLock = null;

    // null = la carga ha fallado (NO se debe guardar encima). Jugador nuevo = stats a cero.
    public async Task<PlayerStatsData> LoadStatsAsync()
    {
        try
        {
            var results = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { StatsKey }
            );

            if (results.TryGetValue(StatsKey, out Item item))
            {
                statsWriteLock = item.WriteLock;
                return item.Value.GetAs<PlayerStatsData>();
            }

            statsWriteLock = null;
            return new PlayerStatsData();
        }
        catch (Exception e)
        {
            Debug.LogError($"Error loading stats: {e}");
            return null;
        }
    }

    public async Task<bool> SaveStatsAsync(PlayerStatsData stats)
    {
        try
        {
            var data = new Dictionary<string, SaveItem>
            {
                { StatsKey, new SaveItem(stats, statsWriteLock) }
            };

            var result = await CloudSaveService.Instance.Data.Player.SaveAsync(data);
            statsWriteLock = result[StatsKey];
            Debug.Log($"Stats saved: {stats}");
            return true;
        }
        catch (CloudSaveException e)
        {
            Debug.LogWarning($"Error saving stats: {e.Message}");
            return false;
        }
    }
    #endregion
}