using System;
using Unity.Collections;
using Unity.Netcode;

namespace Learn.Module02
{
    // Ders 2.4: Kendi veri tipimiz. Bir oyuncunun "kartı": adı ve renk numarası.
    //
    // Ağdan gidebilmesi için NGO'ya iki şey söylüyoruz:
    //  1) INetworkSerializable: "beni şu sırayla yaz / şu sırayla oku" (NetworkSerialize).
    //  2) IEquatable: NetworkVariable "değer değişti mi?" diye bakarken Equals'ı kullanır.
    //     Değişmediyse ağa hiçbir şey göndermez.
    public struct PlayerCard : INetworkSerializable, IEquatable<PlayerCard>
    {
        // string değil FixedString32Bytes: boyutu sabit (en fazla 29 bayt yazı).
        // Türkçe harfler (ç, ğ, ı, ö, ş, ü) 2 bayt tutar, İngilizce harfler 1 bayt.
        public FixedString32Bytes Name;
        public byte ColorIndex;

        // Aynı metot hem yazmak (gönderen) hem okumak (alan) için çalışır.
        // Sıra iki tarafta da aynı olmalı: önce Name, sonra ColorIndex.
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Name);
            serializer.SerializeValue(ref ColorIndex);
        }

        public bool Equals(PlayerCard other) => Name.Equals(other.Name) && ColorIndex == other.ColorIndex;
        public override bool Equals(object obj) => obj is PlayerCard other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Name, ColorIndex);

        public override string ToString() => $"{Name} (renk {ColorIndex})";
    }
}
