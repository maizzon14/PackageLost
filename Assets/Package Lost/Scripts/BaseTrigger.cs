using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using System.Linq.Expressions;

public class BaseTrigger : NetworkBehaviour
{
	[SerializeField] private int baseIndex;

	private readonly HashSet<NetworkObject> cajasDentro = new HashSet<NetworkObject>();

    private void OnTriggerEnter(Collider other)
	{
		if (!IsServer)
			return;

		if (!other.CompareTag("Box"))
			return;

        PlayerStats.CreditDelivery(other.GetComponentInParent<NetworkObject>());
        if (BasePoints.Instance != null)
			BasePoints.Instance.AddPoint(baseIndex,1);

        NetworkObject box = other.GetComponentInParent<NetworkObject>();

		if(box != null && box.transform.parent == null)
		{
			cajasDentro.Add(box);
        }
    }

	private void OnTriggerExit(Collider other)
	{
		if (!IsServer)
			return;

		if (!other.CompareTag("Box"))
			return;
		if (BasePoints.Instance != null)
			BasePoints.Instance.AddPoint(baseIndex,-1);

		NetworkObject box = other.GetComponentInParent<NetworkObject>();

		if (box != null && !cajasDentro.Remove(box))
			return;

		if (box.transform.parent == null) return;

		PlayerMatchStats ladron = box.transform.parent.GetComponentInParent<PlayerMatchStats>();

		if(ladron == null || BasePoints.Instance == null) return;

		if(BasePoints.Instance.TryGetOwner(baseIndex, out ulong ownerId) && ownerId != ladron.OwnerClientId)
		{
			ladron.AddStolenPackageServer(box);
			Debug.Log($"Jugador {ladron.OwnerClientId} ha robado un paquete de la base {baseIndex + 1}");
		}
    }
}
