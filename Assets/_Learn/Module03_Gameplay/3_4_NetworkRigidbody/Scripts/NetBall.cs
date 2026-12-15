using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Learn.Module03
{
    // Ders 3.4: Ağdaki top. Sahnede hazır duruyor (in-scene placed).
    //
    // Prefab'da: Rigidbody + NetworkTransform (Server) + NetworkRigidbody.
    // NetworkRigidbody şunu yapar: yetkisi olan (burada SUNUCU) fizik hesaplar,
    // diğerlerinde Rigidbody "kinematik" yapılır = fizik kapalı, yeri NetworkTransform'dan gelir.
    [RequireComponent(typeof(NetworkRigidbody))]
    public class NetBall : NetworkBehaviour
    {
        public static readonly List<NetBall> All = new List<NetBall>();

        public Rigidbody Body { get; private set; }
        NetworkRigidbody netBody;
        Vector3 startPos;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            netBody = GetComponent<NetworkRigidbody>();
            startPos = transform.position;
        }

        public override void OnNetworkSpawn() => All.Add(this);
        public override void OnNetworkDespawn() => All.Remove(this);

        // Bu bilgisayar bu topun fiziğini hesaplıyor mu? (NetworkRigidbody'nin verdiği karar)
        public bool SimulatesHere => !Body.isKinematic;

        // Sunucu: topu başlangıç yerine koy, hızını sıfırla.
        public void ServerReset()
        {
            if (!IsServer) return;
            netBody.SetLinearVelocity(Vector3.zero);
            netBody.SetAngularVelocity(Vector3.zero);
            netBody.SetPosition(startPos);
            transform.position = startPos;
        }
    }
}
