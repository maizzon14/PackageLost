using Unity.Netcode;
using System;

public struct InfoBase : INetworkSerializable, IEquatable<InfoBase>
{
    public bool ocupada;
    public ulong duenoClientId;
    public int puntos;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref ocupada);
        serializer.SerializeValue(ref puntos);
        if (ocupada)
            serializer.SerializeValue(ref duenoClientId);
        
    }

    public bool Equals(InfoBase other)
    {
        return ocupada == other.ocupada && duenoClientId == other.duenoClientId && puntos == other.puntos;
        
        
    }
}
