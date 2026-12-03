using Unity.Netcode;
using UnityEngine;

namespace Learn.Module01
{
    // Ders 1.3: Bir ağ nesnesinin yaşam döngüsünü sırasıyla loglar.
    // Unity metotları (Awake/Start/OnDestroy) ile ağ metotlarını
    // (OnNetworkSpawn/OnNetworkDespawn) yan yana görmek için.
    public class LifecycleLogger : NetworkBehaviour
    {
        void Awake() => Log("Awake");

        void Start() => Log("Start");

        // "Ağ dünyasının Start'ı": nesne ağa kaydoldu, kimliğini aldı.
        // IsOwner / IsServer / OwnerClientId burada artık güvenilir.
        public override void OnNetworkSpawn()
        {
            Log($"OnNetworkSpawn  objectId={NetworkObjectId}  ownerId={OwnerClientId}  IsOwner={IsOwner}");
        }

        // Nesne ağdan çıkarıldı (despawn). Genelde hemen ardından OnDestroy gelir.
        public override void OnNetworkDespawn() => Log("OnNetworkDespawn");

        // NetworkBehaviour'ın kendi OnDestroy'u var; base çağrısını unutma.
        public override void OnDestroy()
        {
            Log("OnDestroy");
            base.OnDestroy();
        }

        void Log(string step)
        {
            // Spawn olmadan önce ağ bayrakları geçersiz, o yüzden önce IsSpawned kontrolü.
            string side = !IsSpawned ? "not spawned" : IsHost ? "Host" : IsServer ? "Server" : "Client";
            Debug.Log($"[1.3 {Time.realtimeSinceStartup:F1}s] [{side}] {name}: {step}");
        }
    }
}
