using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;

public class PlayerMatchStats : NetworkBehaviour
{
    // La escribe el servidor (que es quien ve las bases) y la lee el dueño
    public NetworkVariable<int> PackagesStolen = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private readonly HashSet<ulong> cajasRobadas = new HashSet<ulong>();   // solo se usa en el servidor

    private int hitsLanded;   // solo se usa en el owner
    private bool summarySent;

    // Lo llama PlayerHit (en el owner)
    public void RegisterHit()
    {
        if (IsOwner) hitsLanded++;
    }

    // Lo llama BaseTrigger (en el servidor)
    public void AddStolenPackageServer(NetworkObject box)
    {
        if (!IsServer) return;

        if(cajasRobadas.Add(box.NetworkObjectId))
        {
            PackagesStolen.Value++;
        }
    }

    private void SendSummary()
    {
        // Solo el dueño manda SUS datos, si no el host contaría a todos
        if (!IsOwner || summarySent) return;
        summarySent = true;

        if (AnalyticsManager.Instance != null)
            AnalyticsManager.Instance.RecordMatchSummary(hitsLanded, PackagesStolen.Value);
    }

    private void OnApplicationQuit() => SendSummary();   // al parar el Play o cerrar el juego

    public override void OnNetworkDespawn()               // al desconectarse de la partida
    {
        SendSummary();
        base.OnNetworkDespawn();
    }
}