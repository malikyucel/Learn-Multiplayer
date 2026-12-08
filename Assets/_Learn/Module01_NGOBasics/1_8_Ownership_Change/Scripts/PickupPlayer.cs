using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module01
{
    // Ders 1.8: Kutu alıp bırakan oyuncu.
    //   [WASD] hareket (1.4)
    //   [E] yakındaki kutuyu almak için sunucuya istek (RPC + NetworkObjectReference)
    //   [Q] elindeki kutuyu bırakmak için istek
    //   [F] KIR: sahipliği kendin almaya çalış (ChangeOwnership'i client'ta çağır)
    public class PickupPlayer : NetworkBehaviour
    {
        [SerializeField] float speed = 5f;

        public override void OnNetworkSpawn()
        {
            name = $"Player (owner {OwnerClientId})";
            if (IsOwner)
                transform.position = new Vector3(OwnerClientId * 2f - 1f, 0.5f, -3f);
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            // Hareket (1.4)
            Vector3 dir = Vector3.zero;
            if (kb.wKey.isPressed) dir.z += 1f;
            if (kb.sKey.isPressed) dir.z -= 1f;
            if (kb.dKey.isPressed) dir.x += 1f;
            if (kb.aKey.isPressed) dir.x -= 1f;
            if (dir != Vector3.zero)
                transform.position += dir.normalized * (speed * Time.deltaTime);

            if (kb.eKey.wasPressedThisFrame)
            {
                Crate crate = FindNearestCrate();
                // Bir nesneyi RPC ile göndermek için NetworkObjectReference kullanılır.
                // (Nesnenin kendisi gönderilemez; sadece "hangi nesne" bilgisi = NetworkObjectId gider.)
                if (crate != null) RequestPickupRpc(crate.NetworkObject);
            }

            if (kb.qKey.wasPressedThisFrame)
            {
                Crate crate = FindMyHeldCrate();
                if (crate != null) RequestDropRpc(crate.NetworkObject);
            }

            if (kb.fKey.wasPressedThisFrame)
            {
                Crate crate = FindNearestCrate();
                if (crate != null)
                {
                    // KIR: Client'ta bu çağrı NGO tarafından reddedilir:
                    // "Only the server can change ownership! (ignoring)"
                    crate.NetworkObject.ChangeOwnership(NetworkManager.LocalClientId);
                }
            }
        }

        // ---------------- RPC'ler: gövdeler SUNUCUDA çalışır ----------------

        [Rpc(SendTo.Server)]
        void RequestPickupRpc(NetworkObjectReference crateRef, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (sender != OwnerClientId) return; // 1.6: client'a güvenme

            // Referansı sunucudaki gerçek nesneye çevir. Nesne yoksa (despawn olmuşsa) false döner.
            if (!crateRef.TryGet(out NetworkObject crateObject)) return;
            if (!crateObject.TryGetComponent(out Crate crate)) return;

            // Mesafeyi sunucu, KENDİ bildiği oyuncu pozisyonuyla kontrol eder.
            crate.ServerTryPickup(sender, transform.position);
        }

        [Rpc(SendTo.Server)]
        void RequestDropRpc(NetworkObjectReference crateRef, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (sender != OwnerClientId) return;
            if (!crateRef.TryGet(out NetworkObject crateObject)) return;
            if (!crateObject.TryGetComponent(out Crate crate)) return;

            crate.ServerTryDrop(sender);
        }

        // ---------------- Yardımcılar (sahibin makinesinde çalışır) ----------------

        Crate FindNearestCrate()
        {
            Crate best = null;
            float bestDist = Crate.Range;
            foreach (var c in FindObjectsByType<Crate>(FindObjectsSortMode.None))
            {
                if (!c.IsSpawned) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d <= bestDist) { best = c; bestDist = d; }
            }
            return best;
        }

        Crate FindMyHeldCrate()
        {
            foreach (var c in FindObjectsByType<Crate>(FindObjectsSortMode.None))
                if (c.IsSpawned && c.IsOwner && c.IsHeld) return c;
            return null;
        }

        void OnGUI()
        {
            if (!IsSpawned || !IsOwner) return;

            GUILayout.BeginArea(new Rect(Screen.width - 340, 10, 330, 115), GUI.skin.box);
            GUILayout.Label("[WASD] hareket");
            GUILayout.Label("[E] yakındaki kutuyu al    [Q] elindekini bırak");
            GUILayout.Label("[F] KIR: sahipliği kendin almayı dene");
            Crate held = FindMyHeldCrate();
            GUILayout.Label($"Elimde: {(held != null ? held.name : "hiçbir şey")}");
            GUILayout.EndArea();
        }
    }
}
