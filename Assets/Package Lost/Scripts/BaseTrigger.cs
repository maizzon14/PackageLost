using System;
using UnityEngine;
using Unity.Netcode;

public class BaseTrigger : NetworkBehaviour
{
	[SerializeField] private int baseIndex;

	private void OnTriggerEnter(Collider other)
	{
		if (!IsServer)
			return;

		if (!other.CompareTag("Box"))
			return;

        PlayerStats.CreditDelivery(other.GetComponentInParent<NetworkObject>());
        if (BasePoints.Instance != null)
			BasePoints.Instance.AddPoint(baseIndex,1);
	}

	private void OnTriggerExit(Collider other)
	{
		if (!IsServer)
			return;

		if (!other.CompareTag("Box"))
			return;
		if (BasePoints.Instance != null)
			BasePoints.Instance.AddPoint(baseIndex,-1);
	}
}
