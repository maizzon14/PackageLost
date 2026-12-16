using UnityEngine;
using Unity.Netcode;
using TMPro;


public class BasePoints : NetworkBehaviour
{
	public static BasePoints Instance;

	private NetworkList<InfoBase> bases;

	[SerializeField] private TMP_Text[] textos = new TMP_Text[4];

	private void Awake()
	{
		// Las listas de red se crean aquí, antes de que el objeto haga spawn
		bases = new NetworkList<InfoBase>();
	}

	public override void OnNetworkSpawn()
	{
		base.OnNetworkSpawn();

		Instance = this;

		if (IsServer)
		{
			// 1. Crear las bases vacías (solo la primera vez)
			if (bases.Count == 0)
			{
				for (int i = 0; i < textos.Length; i++)
				{
					bases.Add(new InfoBase { ocupada = false, puntos = 0 });
				}
			}

			// 2. Dar base a los jugadores que YA estaban conectados (vienen del Lobby)
			foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
			{
				AsignarBase(clientId);
			}

			// 3. Escuchar conexiones y desconexiones futuras
			NetworkManager.OnClientConnectedCallback += AsignarBase;
			NetworkManager.OnClientDisconnectCallback += LiberarBase;
		}

		// 4. Pintar el estado actual (en todas las máquinas)
		for (int i = 0; i < bases.Count; i++)
		{
			PintarBase(i, bases[i]);
		}

		// 5. Escuchar los cambios que vengan a partir de ahora
		bases.OnListChanged += OnBasesChanged;
	}

	public override void OnNetworkDespawn()
	{
		if (IsServer && NetworkManager != null)
		{
			NetworkManager.OnClientConnectedCallback -= AsignarBase;
			NetworkManager.OnClientDisconnectCallback -= LiberarBase;
		}

		bases.OnListChanged -= OnBasesChanged;

		if (Instance == this)
			Instance = null;

		base.OnNetworkDespawn();
	}

	// ---------- Asignar y liberar bases (solo servidor) ----------

	private void AsignarBase(ulong clientId)
	{
		if (!IsServer)
			return;

		// 1. Si este jugador ya tiene base, no hacemos nada
		for (int i = 0; i < bases.Count; i++)
		{
			if (bases[i].ocupada && bases[i].duenoClientId == clientId)
				return;
		}

		// 2. Buscar la primera base libre y ocuparla
		for (int i = 0; i < bases.Count; i++)
		{
			if (!bases[i].ocupada)
			{
				InfoBase copia = bases[i];          // copiar
				copia.ocupada = true;               // modificar
				copia.duenoClientId = clientId;
				bases[i] = copia;                   // reasignar -> se envía a todos

				Debug.Log($"Base {i + 1} asignada al jugador {clientId}");
				return;                             // solo una base por jugador
			}
		}

		Debug.LogWarning($"No quedan bases libres para el jugador {clientId}");
	}

	private void LiberarBase(ulong clientId)
	{
		if (!IsServer)
			return;

		for (int i = 0; i < bases.Count; i++)
		{
			if (bases[i].ocupada && bases[i].duenoClientId == clientId)
			{
				InfoBase copia = bases[i];
				copia.ocupada = false;
				copia.duenoClientId = 0;            // dejar los datos limpios
				// Los puntos se quedan: salen de las cajas que siguen dentro de la base
				bases[i] = copia;

				Debug.Log($"Base {i + 1} liberada (el jugador {clientId} se ha desconectado)");
				return;
			}
		}
	}

	// ---------- Puntos ----------

	public void AddPoint(int baseIndex, int puntos)
	{
		if (!IsServer)
			return;

		if (baseIndex < 0 || baseIndex >= bases.Count)
			return;

		InfoBase copia = bases[baseIndex];
		copia.puntos = Mathf.Max(0, copia.puntos + puntos);
		bases[baseIndex] = copia;
	}

	public int GetScore(int baseIndex)
	{
		if (baseIndex < 0 || baseIndex >= bases.Count)
			return 0;

		return bases[baseIndex].puntos;
	}

	// ---------- Interfaz ----------

	private void OnBasesChanged(NetworkListEvent<InfoBase> cambio)
	{
		// Esta lista solo genera Add (al crear las bases) y Value (al cambiarlas)
		if (cambio.Type != NetworkListEvent<InfoBase>.EventType.Add &&
		    cambio.Type != NetworkListEvent<InfoBase>.EventType.Value)
			return;

		if (cambio.Type == NetworkListEvent<InfoBase>.EventType.Value)
			Debug.Log($"Base {cambio.Index + 1}: {cambio.PreviousValue.puntos} -> {cambio.Value.puntos} puntos");

		PintarBase(cambio.Index, cambio.Value);
	}

	public void PintarBase(int indice, InfoBase info)
	{
		if (indice < 0 || indice >= textos.Length || textos[indice] == null)
			return;

		int numeroBase = indice + 1;
		string textoPuntos = info.puntos == 1 ? "1 punto" : $"{info.puntos} puntos";

		string texto;
		bool esMia = false;

		if (info.ocupada)
		{
			esMia = info.duenoClientId == NetworkManager.LocalClientId;
			string dueno = esMia
				? $"Jugador {info.duenoClientId} (tú)"
				: $"Jugador {info.duenoClientId}";

			texto = $"Base {numeroBase} - {textoPuntos}";
		}
		else
		{
			texto = $"Base {numeroBase} - {textoPuntos}";
		}

		textos[indice].text = texto;
		textos[indice].color = esMia ? Color.yellow : Color.white;
	}

    public bool TryGetOwner(int baseIndex, out ulong ownerId)
    {
        ownerId = 0;
        if (baseIndex < 0 || baseIndex >= bases.Count || !bases[baseIndex].ocupada) return false;
        ownerId = bases[baseIndex].duenoClientId;
        return true;
    }
}
