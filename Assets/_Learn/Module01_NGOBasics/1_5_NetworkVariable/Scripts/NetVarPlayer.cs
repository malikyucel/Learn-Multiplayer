using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module01
{
    // Ders 1.5: NetworkVariable = ağda senkronize olan değişken.
    //   score      → NetworkVariable, SAHİP yazar   (Space)
    //   localScore → normal int, hiç senkronize olmaz (Space ile birlikte artar, karşılaştırma için)
    //   colorIndex → NetworkVariable, SADECE SUNUCU yazar (C). Client denerse NGO izin vermez.
    public class NetVarPlayer : NetworkBehaviour
    {
        // Okuma: herkes. Yazma: sahibi.
        readonly NetworkVariable<int> score = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // İzin belirtmezsen varsayılan: herkes okur, SADECE SUNUCU yazar.
        readonly NetworkVariable<int> colorIndex = new NetworkVariable<int>(0);

        // Karşılaştırma için: sıradan bir değişken. Ağdan haberi yok.
        int localScore;

        static readonly Color[] Palette =
        {
            new Color(0.7f, 0.7f, 0.7f), // 0 gri (başlangıç)
            new Color(1f, 0.35f, 0.3f),  // 1 kırmızı
            new Color(0.3f, 0.85f, 0.4f),// 2 yeşil
            new Color(0.3f, 0.55f, 1f),  // 3 mavi
            new Color(1f, 0.85f, 0.2f),  // 4 sarı
        };

        Renderer rend;
        Camera cam;
        GUIStyle style;
        float deniedUntil; // "izin yok" uyarısını kısa süre göstermek için

        public override void OnNetworkSpawn()
        {
            rend = GetComponent<Renderer>();
            name = $"Player (owner {OwnerClientId})";

            // Değer DEĞİŞTİĞİNDE haber ver. (Sonradan bağlananın aldığı İLK değerde tetiklenmez!)
            colorIndex.OnValueChanged += OnColorChanged;

            // Bu yüzden mevcut değeri spawn anında bir kez kendimiz uyguluyoruz.
            // KIR adımı [K]: bu satırı atla → sonradan bağlanan yanlış renk görür.
            if (!NetVarLessonPanel.SkipInitialApply)
                ApplyColor(colorIndex.Value);

            // Oyuncular üst üste doğmasın (pozisyonu 1.4'teki gibi NetworkTransform taşır).
            if (IsOwner)
                transform.position = new Vector3(OwnerClientId * 2f - 1f, 0.5f, 0f);
        }

        public override void OnNetworkDespawn()
        {
            // Abone olduğun olaydan çık.
            colorIndex.OnValueChanged -= OnColorChanged;
        }

        void OnColorChanged(int previous, int current)
        {
            Debug.Log($"[1.5] {name}: colorIndex {previous} → {current}");
            ApplyColor(current);
        }

        void ApplyColor(int index) => rend.material.color = Palette[index % Palette.Length];

        void Update()
        {
            if (!IsSpawned || !IsOwner) return; // 1.4: input'u sadece sahip okur
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.spaceKey.wasPressedThisFrame)
            {
                score.Value++;   // ağa gider
                localScore++;    // sadece bu makinede kalır
            }

            if (kb.cKey.wasPressedThisFrame)
            {
                // Client'ta bu izin false. Yine de deniyoruz ki NGO'nun hatasını Console'da gör.
                if (!colorIndex.CanClientWrite(NetworkManager.LocalClientId))
                    deniedUntil = Time.time + 2f;

                colorIndex.Value = (colorIndex.Value + 1) % Palette.Length;
            }
        }

        void OnGUI()
        {
            if (!IsSpawned) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.2f);
            if (screen.z < 0) return;

            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 12 };

            string text =
                $" Owner: {OwnerClientId}{(IsOwner ? "  (BEN)" : "")}\n" +
                $" score (NetworkVariable): {score.Value}\n" +
                $" localScore (normal int): {localScore}\n" +
                $" colorIndex (NetworkVariable): {colorIndex.Value}";
            if (Time.time < deniedUntil)
                text += "\n <color=red>Yazma izni yok! Console'a bak.</color>";

            float h = Time.time < deniedUntil ? 82 : 66;
            var rect = new Rect(screen.x - 110, Screen.height - screen.y - h, 220, h);
            style.richText = true;
            GUI.Box(rect, text, style);
        }
    }
}
