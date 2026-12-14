using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module03
{
    // Ders 3.3: NetworkAnimator. Animasyonu herkese aynı göstermek.
    //
    // Animator'ın "parametreleri" var: Speed (float), Jump ve Spin (trigger).
    // Animasyonu bu parametreler seçer: Speed > 0.1 → yürüme, Jump → zıpla, Spin → dön.
    // NetworkAnimator, sahibinin Animator'ını izler ve değişen parametreleri + durum geçişlerini herkese yollar.
    //
    //   float / int / bool → Animator'a normal yaz (animator.SetFloat). NetworkAnimator değişikliği kendisi görür.
    //   trigger            → networkAnimator.SetTrigger ile ver. (Trigger tek seferlik: Animator onu hemen "yer".)
    //
    // Bu sahnede yetki SAHİBİNDE (NetworkAnimator Authority Mode: Owner, NetworkTransform da Owner).
    [RequireComponent(typeof(NetworkAnimator))]
    public class AnimPlayer : NetworkBehaviour
    {
        static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),
            new Color(1f, 0.45f, 0.25f),
            new Color(0.3f, 0.85f, 0.4f),
            new Color(0.75f, 0.4f, 0.95f),
        };

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int JumpHash = Animator.StringToHash("Jump");
        static readonly int SpinHash = Animator.StringToHash("Spin");

        [SerializeField] float speed = 5f;

        Animator animator;
        NetworkAnimator netAnimator;

        bool speedSynced = true; // [K] KIR: Speed parametresini ağa gönderme
        int jumps, spins, wrongJumps;

        Camera cam;
        GUIStyle labelStyle, rich;

        void Awake()
        {
            animator = GetComponent<Animator>();
            netAnimator = GetComponent<NetworkAnimator>();
        }

        public override void OnNetworkSpawn()
        {
            name = $"Player {OwnerClientId}";
            GetComponentInChildren<Renderer>().material.color = Palette[OwnerClientId % (ulong)Palette.Length];
            if (IsOwner)
                transform.position = new Vector3(-3f + 2f * (OwnerClientId % 4), 0f, -3f);
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            // ---- Yürü ----
            Vector3 dir = Vector3.zero;
            if (kb.wKey.isPressed) dir.z += 1f;
            if (kb.sKey.isPressed) dir.z -= 1f;
            if (kb.dKey.isPressed) dir.x += 1f;
            if (kb.aKey.isPressed) dir.x -= 1f;
            dir = dir.normalized;
            transform.position += dir * (speed * Time.deltaTime);

            // float parametre: Animator'a normal yaz. NetworkAnimator değiştiğini görüp gönderir.
            animator.SetFloat(SpeedHash, dir.magnitude);

            // ---- Trigger'lar: NetworkAnimator üzerinden ----
            if (kb.spaceKey.wasPressedThisFrame) { netAnimator.SetTrigger(JumpHash); jumps++; }
            if (kb.eKey.wasPressedThisFrame) { netAnimator.SetTrigger(SpinHash); spins++; }

            // ---- KIR 1: Speed'i ağa gönderme ----
            if (kb.kKey.wasPressedThisFrame)
            {
                speedSynced = !speedSynced;
                netAnimator.EnableParameterSynchronization(SpeedHash, speedSynced);
            }

            // ---- KIR 2: başkasının Animator'ına doğrudan dokun ----
            if (kb.bKey.wasPressedThisFrame) PokeOthersWrongWay();
        }

        // YANLIŞ YOL: Başkasının küpünün Animator'ına doğrudan trigger ver.
        // Animator sıradan bir Unity bileşeni: ağdan habersiz. Sadece SENİN ekranında zıplar.
        // (networkAnimator.SetTrigger da işe yaramazdı: sahibi değilsin, sessizce yok sayılır.)
        void PokeOthersWrongWay()
        {
            foreach (var other in FindObjectsByType<AnimPlayer>(FindObjectsSortMode.None))
            {
                if (other == this || !other.IsSpawned) continue;
                other.animator.SetTrigger(JumpHash);
                wrongJumps++;
            }
            Debug.Log("[3.3] Başkalarının Animator'ına doğrudan Jump verdin. Sadece bu pencerede zıpladılar, diğer pencereye bak!");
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
            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.8f);
            if (screen.z < 0) return;
            labelStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            string me = IsOwner ? " (sen)" : "";
            // Bu penceredeki Animator'ın gördüğü Speed değeri: diğer pencereyle karşılaştır.
            GUI.Box(new Rect(screen.x - 80, Screen.height - screen.y - 12, 160, 24),
                $"Oyuncu {OwnerClientId}{me}  Speed={animator.GetFloat(SpeedHash):F0}", labelStyle);
        }

        void DrawPanel()
        {
            rich ??= new GUIStyle(GUI.skin.label) { richText = true };
            string Red(string s) => $"<color=#ff7070>{s}</color>";
            GUILayout.BeginArea(new Rect(Screen.width - 400, 10, 390, 230), GUI.skin.box);
            GUILayout.Label("3.3 – NetworkAnimator");
            GUILayout.Label("WASD yürü (Speed) · [Space] zıpla (Jump) · [E] dön (Spin)");
            GUILayout.Label($"Gönderilen trigger: Jump {jumps}   Spin {spins}");
            GUILayout.Space(4);
            GUILayout.Label($"[K] Speed ağa gidiyor mu: {(speedSynced ? "EVET" : Red("HAYIR (KIR)"))}", rich);
            GUILayout.Label($"[B] Başkalarını YANLIŞ yoldan zıplat (Animator'a direkt): {wrongJumps}");
            GUILayout.Space(4);
            GUILayout.Label("Etiketlerdeki Speed değerini iki pencerede karşılaştır.");
            GUILayout.EndArea();
        }
    }
}
