using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module01
{
    // Ders 1.7: Oyun çalışırken ağ nesnesi yaratmak (Spawn) ve yok etmek (Despawn).
    //   [B] Sunucudan top iste → sunucu Instantiate + SpawnWithOwnership → herkeste görünür
    //   [G] KIR: Top'u kendin yarat ve Spawn() dene → client'ta NGO reddeder, top sadece sende kalır (hayalet)
    public class SpawnerPlayer : NetworkBehaviour
    {
        [Tooltip("Spawn edilecek top prefab'ı. DefaultNetworkPrefabs listesinde OLMAK ZORUNDA.")]
        [SerializeField] NetworkObject ballPrefab;

        public override void OnNetworkSpawn()
        {
            name = $"Player (owner {OwnerClientId})";
            if (IsOwner)
                transform.position = new Vector3(OwnerClientId * 2f - 1f, 0.5f, -3f);
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner) return; // 1.4: tuşları sadece sahip okur
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.bKey.wasPressedThisFrame) RequestBallRpc(); // 1.6: sunucudan iste
            if (kb.gKey.wasPressedThisFrame) SpawnGhostBall();
        }

        // ------------------------------------------------------------------
        // DOĞRU YOL: Spawn'ı sunucu yapar.
        // ------------------------------------------------------------------
        [Rpc(SendTo.Server)]
        void RequestBallRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (sender != OwnerClientId) return; // 1.6: client'a güvenme

            // 1) Instantiate: SADECE sunucuda bir kopya oluşur. Henüz ağda yok.
            NetworkObject ball = Instantiate(ballPrefab, transform.position + Vector3.forward, Quaternion.identity);

            // 2) Spawn: nesneyi ağa kaydet. Artık her client kendi kopyasını oluşturur.
            //    SpawnWithOwnership: sahibi isteyen client olsun (top onun renginde).
            ball.SpawnWithOwnership(sender);

            Debug.Log($"[1.7 Sunucu] client {sender} için top spawn edildi (objectId {ball.NetworkObjectId}).");
        }

        // ------------------------------------------------------------------
        // YANLIŞ YOL (KIR): Spawn'ı client yapmaya çalışır.
        // ------------------------------------------------------------------
        void SpawnGhostBall()
        {
            NetworkObject ball = Instantiate(ballPrefab, transform.position + Vector3.forward, Quaternion.identity);

            // Host'ta bu çalışır (host sunucu). Client'ta NGO hata loglar ve reddeder:
            // "Only server can spawn NetworkObjects." Top yine de SENİN makinende durur.
            ball.Spawn();

            if (!ball.IsSpawned)
                Debug.LogWarning("[1.7] Spawn reddedildi! Bu top sadece benim ekranımda, kimse görmüyor.");
        }

        void OnGUI()
        {
            if (!IsSpawned || !IsOwner) return; // her pencerede bir panel

            int spawned = 0, ghosts = 0;
            foreach (var b in FindObjectsByType<NetBall>(FindObjectsSortMode.None))
                if (b.IsSpawned) spawned++; else ghosts++;

            GUILayout.BeginArea(new Rect(Screen.width - 340, 10, 330, 115), GUI.skin.box);
            GUILayout.Label("[B]  Sunucudan top iste (RPC → Spawn)");
            GUILayout.Label("[G]  KIR: topu kendin spawn etmeyi dene");
            GUILayout.Label($"Bu penceredeki toplar:  ağda {spawned}  |  hayalet {ghosts}");
            GUILayout.EndArea();
        }
    }
}
