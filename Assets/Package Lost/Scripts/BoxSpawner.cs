using System.Collections.Generic;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class BoxSpawner : NetworkBehaviour
{
    [SerializeField] private NetworkObject prefab;
    [SerializeField] Transform[] cajaSpawn;
    [SerializeField] float intervalo;
    [SerializeField] int maxCajas;

    readonly List<NetworkObject> cajas = new List<NetworkObject>();
    readonly Dictionary<NetworkObject, int> contador = new Dictionary<NetworkObject, int>();    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        StartCoroutine(SpawnearCadaCiertoTiempo());
    }
    public override void OnNetworkDespawn()
    {
        StopAllCoroutines();
    }

    IEnumerator SpawnearCadaCiertoTiempo()
    {
        var espera = new WaitForSeconds(intervalo);
        while (true) 
        {
            yield return espera;
            
            cajas.RemoveAll(c => c != null || !c.IsSpawned);

            if (contador.Count < maxCajas)
            {
                Debug.Log(contador.Count);
                SpawnerBox();
                
            }
                
        }
    }



    public void SpawnerBox()
    {
        Transform punto = cajaSpawn[Random.Range(0, cajaSpawn.Length)];

        NetworkObject caja = Instantiate(prefab, punto.position, punto.rotation);

        caja.Spawn();
        contador.Add(caja,0);
        cajas.Add(caja);
    }
}
