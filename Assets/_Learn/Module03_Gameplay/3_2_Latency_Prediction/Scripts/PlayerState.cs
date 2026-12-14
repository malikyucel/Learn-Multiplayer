using System;
using Unity.Netcode;
using UnityEngine;

namespace Learn.Module03
{
    // Ders 3.2: Sunucunun bir oyuncu için söylediği "gerçek".
    //   Position: sunucuya göre küp nerede
    //   LastSeq:  sunucu bu oyuncunun KAÇ NUMARALI girdisine kadar işledi
    // LastSeq sayesinde client "hangi girdilerim sunucuya ulaştı, hangileri hâlâ yolda?" bilir.
    public struct PlayerState : INetworkSerializable, IEquatable<PlayerState>
    {
        public Vector3 Position;
        public uint LastSeq;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref LastSeq);
        }

        public bool Equals(PlayerState other) => Position == other.Position && LastSeq == other.LastSeq;
        public override bool Equals(object obj) => obj is PlayerState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Position, LastSeq);
    }
}
