using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module03
{
    // Ders 3.5: Ateş eden oyuncu. WASD yürü (NetworkTransform Owner), [Space] basılı tut = seri ateş.
    // Mermiyi SUNUCU spawn eder (FireRpc). Havuz devrede mi değil mi, bu kod bilmez:
    // InstantiateAndSpawn, NGO'da kayıtlı handler'a (BulletPool) sorar.
    public class ShooterPlayer : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),
            new Color(1f, 0.45f, 0.25f),
            new Color(0.3f, 0.85f, 0.4f),
            new Color(0.75f, 0.4f, 0.95f),
        };

        const float Speed = 5f;
        const float ArenaHalfSize = 8.5f;
        const float FireInterval = 1f / 15f; // saniyede 15 mermi

        Vector3 aim = Vector3.forward;
        float nextFire;
        int shotsFired;

        Camera cam;
        GUIStyle labelStyle, rich;

        public override void OnNetworkSpawn()
        {
            name = $"Player {OwnerClientId}";
            GetComponentInChildren<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];
            if (IsOwner)
                transform.position = new Vector3(-3f + 2f * (OwnerClientId % 4), 0.5f, -4f);
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector3 dir = Vector3.zero;
            if (kb.wKey.isPressed) dir.z += 1f;
            if (kb.sKey.isPressed) dir.z -= 1f;
            if (kb.dKey.isPressed) dir.x += 1f;
            if (kb.aKey.isPressed) dir.x -= 1f;
            if (dir != Vector3.zero)
            {
                aim = dir.normalized; // son yürüdüğün yöne ateş edersin
                Vector3 p = transform.position + aim * (Speed * Time.deltaTime);
                p.x = Mathf.Clamp(p.x, -ArenaHalfSize, ArenaHalfSize);
                p.z = Mathf.Clamp(p.z, -ArenaHalfSize, ArenaHalfSize);
                transform.position = p;
            }

            if (kb.spaceKey.isPressed && Time.time >= nextFire)
            {
                nextFire = Time.time + FireInterval;
                shotsFired++;
                FireRpc(aim);
            }

            // Bu penceredeki ayarlar
            if (kb.kKey.wasPressedThisFrame) BulletPool.PoolingEnabled = !BulletPool.PoolingEnabled;
            if (kb.jKey.wasPressedThisFrame && IsServer) Bullet.ForgetReset = !Bullet.ForgetReset;
            if (kb.cKey.wasPressedThisFrame && BulletPool.Instance != null) BulletPool.Instance.ResetStats();
        }

        [Rpc(SendTo.Server)]
        void FireRpc(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return;
            direction.Normalize(); // 3.1: client'tan gelen yöne aynen güvenme

            var pool = BulletPool.Instance;
            if (pool == null) return;
            Vector3 pos = transform.position + direction * 0.8f;
            // Havuz kayıtlıysa NGO burada BulletPool.Instantiate'i çağırır.
            NetworkObject.InstantiateAndSpawn(pool.Prefab, NetworkManager, OwnerClientId,
                position: pos, rotation: Quaternion.LookRotation(direction));
        }

        // ---------- Ekran ----------

        void OnGUI()
        {
            if (!IsSpawned) return;
            DrawLabel();
            if (IsOwner) DrawPanel();
        }

        void DrawLabel()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1f);
            if (screen.z < 0) return;
            labelStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            string me = IsOwner ? " (sen)" : "";
            GUI.Box(new Rect(screen.x - 70, Screen.height - screen.y - 12, 140, 24), $"Oyuncu {OwnerClientId}{me}", labelStyle);
        }

        void DrawPanel()
        {
            var pool = BulletPool.Instance;
            if (pool == null) return;
            rich ??= new GUIStyle(GUI.skin.label) { richText = true };
            string Red(string s) => $"<color=#ff7070>{s}</color>";
            GUILayout.BeginArea(new Rect(Screen.width - 420, 10, 410, 300), GUI.skin.box);
            GUILayout.Label("3.5 – Object pooling");
            GUILayout.Label($"WASD yürü · [Space] basılı tut = seri ateş · ateşlenen: {shotsFired}");
            GUILayout.Space(4);
            GUILayout.Label($"[K] Havuz (bu pencere): {(BulletPool.PoolingEnabled ? "AÇIK" : Red("KAPALI (KIR): her mermi Instantiate/Destroy"))}", rich);
            if (IsServer)
                GUILayout.Label($"[J] Tekrar kullanılan mermiyi sıfırla: {(Bullet.ForgetReset ? Red("UNUTULDU (KIR)") : "evet")}", rich);
            GUILayout.Space(4);
            GUILayout.Label("<b>Bu bilgisayarın havuzu</b>", rich);
            GUILayout.Label($"Uçan: {pool.Active}   havuzda bekleyen: {pool.InPool}");
            GUILayout.Label($"Instantiate (yeni yaratılan): {pool.Created}   Destroy: {pool.Destroyed}");
            GUILayout.Label($"Havuzdan tekrar kullanılan: {pool.Reused}");
            double perNew = pool.Created > 0 ? pool.InstantiateMs / pool.Created : 0;
            double perReuse = pool.Reused > 0 ? pool.ReuseMs / pool.Reused : 0;
            GUILayout.Label($"Ortalama süre: Instantiate {perNew:F3} ms · havuzdan alma {perReuse:F3} ms");
            GUILayout.Label("[C] sayaçları sıfırla");
            GUILayout.EndArea();
        }
    }
}
