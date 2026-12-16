using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class PlayerStatsData
{
    public int matchesPlayed;
    public int packagesDelivered;
    public int hitsLanded;

    public override string ToString() =>
        $"partidas={matchesPlayed}, paquetes={packagesDelivered}, golpes={hitsLanded}";
}

// Va en el prefab del jugador. Solo el dueño lee y escribe su Cloud Save.
public class PlayerStats : NetworkBehaviour
{
    private const string LobbySceneName = "Lobby";
    private const float SaveInterval = 30f;

    // Solo en el servidor: id de caja -> último jugador que la cogió
    private static readonly Dictionary<ulong, ulong> lastCarrier = new Dictionary<ulong, ulong>();

    private PlayerStatsData stats = new PlayerStatsData();
    private bool isLoaded, isDirty, isSaving;
    public static PlayerStats Local { get; private set; }
    public string Summary => isLoaded
        ? $"Partidas jugadas: {stats.matchesPlayed}\nPaquetes entregados: {stats.packagesDelivered}\nGolpes acertados: {stats.hitsLanded}"
        : "Cargando estadísticas...";

    public override async void OnNetworkSpawn()
    {
        if (IsServer && IsOwner) lastCarrier.Clear();
        if (!IsOwner) return;
        Local = this;

        SceneManager.sceneLoaded += OnSceneLoaded;
        await LoadAsync();
        if (this != null && IsSpawned) StartCoroutine(AutoSave());
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        _ = FlushAsync();
    }

    private async Task LoadAsync()
    {
        PlayerStatsData saved = await CloudSaveManager.Instance.LoadStatsAsync();
        if (saved == null) return;

        // Sumar lo que haya pasado mientras se cargaba
        saved.matchesPlayed += stats.matchesPlayed;
        saved.packagesDelivered += stats.packagesDelivered;
        saved.hitsLanded += stats.hitsLanded;
        stats = saved;
        isLoaded = true;
        Debug.Log($"Stats loaded: {stats}");
    }

    private IEnumerator AutoSave()
    {
        var wait = new WaitForSeconds(SaveInterval);
        while (true)
        {
            yield return wait;
            if (!isLoaded) _ = LoadAsync();   // reintenta si la carga falló
            else _ = FlushAsync();
        }
    }

    [ContextMenu("Guardar ahora")]
    private void SaveNow() => _ = FlushAsync();

    private async Task FlushAsync()
    {
        if (!isLoaded || !isDirty || isSaving || CloudSaveManager.Instance == null) return;

        isSaving = true;
        isDirty = false;
        if (!await CloudSaveManager.Instance.SaveStatsAsync(stats)) isDirty = true;
        isSaving = false;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == LobbySceneName) return;
        stats.matchesPlayed++;
        isDirty = true;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && IsOwner) _ = FlushAsync();
    }

    private void OnApplicationQuit()
    {
        if (IsOwner) _ = FlushAsync();
    }

    [Rpc(SendTo.Owner)]
    public void AddDeliveryRpc()
    {
        stats.packagesDelivered++;
        isDirty = true;
    }

    [Rpc(SendTo.Owner)]
    public void AddHitRpc()
    {
        stats.hitsLanded++;
        isDirty = true;
    }

    public static void RegisterCarrier(ulong boxId, ulong clientId) => lastCarrier[boxId] = clientId;

    public static void CreditDelivery(NetworkObject box)
    {
        if (box == null || !lastCarrier.TryGetValue(box.NetworkObjectId, out ulong clientId)) return;
        lastCarrier.Remove(box.NetworkObjectId); // cada recogida cuenta una sola vez

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client)
            && client.PlayerObject != null
            && client.PlayerObject.TryGetComponent(out PlayerStats playerStats))
        {
            playerStats.AddDeliveryRpc();
        }
    }
}