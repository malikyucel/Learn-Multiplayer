using System;
using Unity.Collections;
using Unity.Netcode;

namespace Learn.Module02
{
    // Ders 2.5: Skor tablosunun BİR satırı.
    //
    // NetworkList<T> için T'nin iki şartı var:
    //  1) unmanaged: içinde string, class, dizi gibi "referans" olmayacak. Bu yüzden ad FixedString (2.4).
    //  2) IEquatable<T>: liste "bu satır değişti mi?", "bu satır listede nerede?" sorularını Equals ile cevaplar.
    // Ağdan gidebilmesi için de 2.4'teki gibi INetworkSerializable.
    public struct ScoreEntry : INetworkSerializable, IEquatable<ScoreEntry>
    {
        public ulong ClientId;            // satır kimin? (sıra değişse de oyuncuyu bununla buluruz)
        public FixedString32Bytes Name;
        public int Score;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref Name);
            serializer.SerializeValue(ref Score);
        }

        public bool Equals(ScoreEntry other) =>
            ClientId == other.ClientId && Name.Equals(other.Name) && Score == other.Score;
        public override bool Equals(object obj) => obj is ScoreEntry other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(ClientId, Name, Score);

        public override string ToString() => $"{Name}: {Score}";
    }
}
