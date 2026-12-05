using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module01
{
    // Ders 1.6: RPC = başka bir makinede bir metodu çalıştırma isteği.
    //   [C] RequestColorChangeRpc → SUNUCUDA çalışır: "rengimi değiştirir misin?"
    //       Sunucu kontrol eder, sonra colorIndex'i (NetworkVariable, sadece sunucu yazar) kendisi yazar.
    //   [P] PulseRpc → HERKESTE çalışır: küp bir kez zıplar. Bir kerelik olay, durum değil.
    //   [X] HİLE: başkasının küpünde RequestColorChangeRpc çağır. Sunucu kontrol etmezse işe yarar.
    public class RpcPlayer : NetworkBehaviour
    {
        // 1.5'teki gibi: herkes okur, SADECE SUNUCU yazar.
        readonly NetworkVariable<int> colorIndex = new NetworkVariable<int>(0);

        static readonly Color[] Palette =
        {
            new Color(0.7f, 0.7f, 0.7f), // 0 gri
            new Color(1f, 0.35f, 0.3f),  // 1 kırmızı
            new Color(0.3f, 0.85f, 0.4f),// 2 yeşil
            new Color(0.3f, 0.55f, 1f),  // 3 mavi
            new Color(1f, 0.85f, 0.2f),  // 4 sarı
        };

        Renderer rend;
        Camera cam;
        GUIStyle style;
        float pulseStart = -10f;  // PulseRpc gelince zıplama animasyonu için
        string note;              // etikette kısa süre görünen mesaj
        float noteUntil;

        public override void OnNetworkSpawn()
        {
            rend = GetComponent<Renderer>();
            name = $"Player (owner {OwnerClientId})";

            colorIndex.OnValueChanged += OnColorChanged;
            ApplyColor(colorIndex.Value); // 1.5'in dersi: ilk değeri kendin uygula

            if (IsOwner)
                transform.position = new Vector3(OwnerClientId * 2f - 1f, 0.5f, 0f);
        }

        public override void OnNetworkDespawn() => colorIndex.OnValueChanged -= OnColorChanged;

        void OnColorChanged(int previous, int current) => ApplyColor(current);

        void ApplyColor(int index) => rend.material.color = Palette[index % Palette.Length];

        // ------------------------------------------------------------------
        // RPC 1: Client → Sunucu
        // İsim "Rpc" ile bitmek ZORUNDA. Gövde SADECE sunucuda çalışır.
        // RpcParams: sunucu isteği kimin gönderdiğini buradan öğrenir.
        // ------------------------------------------------------------------
        [Rpc(SendTo.Server)]
        void RequestColorChangeRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;

            // ALTIN KURAL: client'a güvenme, sunucuda kontrol et.
            // Bu küpün sahibi değilse isteği reddet.
            if (RpcLessonPanel.ServerValidation && sender != OwnerClientId)
            {
                Debug.LogWarning($"[1.6 Sunucu] REDDEDİLDİ: client {sender}, sahibi {OwnerClientId} olan küpün rengini değiştirmek istedi.");
                // Sadece isteyen client'a cevap gönder.
                RejectedRpc(RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }

            colorIndex.Value = (colorIndex.Value + 1) % Palette.Length;
            Debug.Log($"[1.6 Sunucu] client {sender} isteği → {name} rengi = {colorIndex.Value}");
        }

        // ------------------------------------------------------------------
        // RPC 2: Sunucu → tek bir client (hedef çağırırken seçilir)
        // ------------------------------------------------------------------
        [Rpc(SendTo.SpecifiedInParams)]
        void RejectedRpc(RpcParams rpcParams)
        {
            ShowNote("<color=red>Sunucu isteğini REDDETTİ!</color>");
            Debug.LogWarning($"[1.6] {name}: sunucu isteğimi reddetti (sahibi değilim).");
        }

        // ------------------------------------------------------------------
        // RPC 3: Herkes → Herkes. Bir kerelik olay: küp zıplar.
        // Durumu (renk) değil, bir ANI taşır. Sonradan bağlanan bunu görmez.
        // ------------------------------------------------------------------
        [Rpc(SendTo.Everyone)]
        void PulseRpc(RpcParams rpcParams = default)
        {
            pulseStart = Time.time;
            Debug.Log($"[1.6] {name}: PulseRpc geldi (gönderen client {rpcParams.Receive.SenderClientId}).");
        }

        void Update()
        {
            if (!IsSpawned) return;

            // Zıplama animasyonu: PulseRpc'nin geldiği her makinede oynar.
            // Not: Prefab'daki NetworkTransform'da Scale senkronu KAPALI. Açık olsaydı ölçeği
            // NetworkTransform taşırdı ve zıplamanın RPC ile geldiğini göremezdin.
            float t = (Time.time - pulseStart) / 0.4f;
            float bump = t < 1f ? Mathf.Sin(t * Mathf.PI) : 0f;
            transform.localScale = Vector3.one * (1f + 0.6f * bump);

            if (!IsOwner) return; // 1.4: tuşları sadece sahip okur
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.cKey.wasPressedThisFrame) RequestColorChangeRpc(); // sunucudan iste
            if (kb.pKey.wasPressedThisFrame) PulseRpc();              // herkese duyur

            if (kb.xKey.wasPressedThisFrame)
            {
                // HİLE: sahibi olmadığım bir küp bul ve onun RPC'sini çağır.
                foreach (var other in FindObjectsByType<RpcPlayer>(FindObjectsSortMode.None))
                {
                    if (other == this || !other.IsSpawned) continue;
                    other.RequestColorChangeRpc();
                    ShowNote($"Hile denendi: {other.name}");
                    break;
                }
            }
        }

        void ShowNote(string text)
        {
            note = text;
            noteUntil = Time.time + 2f;
        }

        void OnGUI()
        {
            if (!IsSpawned) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.4f);
            if (screen.z < 0) return;

            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 12, richText = true };

            bool showNote = Time.time < noteUntil;
            string text =
                $" Owner: {OwnerClientId}{(IsOwner ? "  (BEN)" : "")}\n" +
                $" colorIndex: {colorIndex.Value}";
            if (showNote) text += $"\n {note}";

            float h = showNote ? 52 : 36;
            GUI.Box(new Rect(screen.x - 110, Screen.height - screen.y - h, 220, h), text, style);
        }
    }
}
