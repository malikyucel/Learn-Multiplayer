using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Learn.Module02
{
    // Ders 2.4: Oyuncu adı ve rengi, kendi veri tipimiz PlayerCard ile.
    //
    // Akış:
    //   Sahibi panelde ad yazar, renk seçer, "Gönder"e basar
    //   → SetCardRpc(card) ile sunucuya gönderir (RPC parametresi = kendi tipimiz)
    //   → sunucu kontrol eder (boş ad, renk numarası) ve Card.Value'ya yazar
    //   → NetworkVariable herkese dağıtır, sonradan katılanlar da görür
    //   → OnValueChanged: herkes etiketi ve rengi günceller.
    public class NamePlayer : NetworkBehaviour
    {
        public static readonly Color[] Palette =
        {
            new Color(0.25f, 0.55f, 1f),   // 0 mavi
            new Color(1f, 0.45f, 0.25f),   // 1 turuncu
            new Color(0.3f, 0.85f, 0.4f),  // 2 yeşil
            new Color(0.9f, 0.8f, 0.2f),   // 3 sarı
            new Color(0.75f, 0.4f, 0.95f), // 4 mor
        };
        static readonly string[] PaletteNames = { "Mavi", "Turuncu", "Yeşil", "Sarı", "Mor" };

        // Sadece sunucu yazar, herkes okur (1.5'teki varsayılan izinler).
        public readonly NetworkVariable<PlayerCard> Card = new NetworkVariable<PlayerCard>();

        [SerializeField] float speed = 5f;

        // Sadece sahibinin paneli için
        string nameInput = "Oyuncu";
        byte colorInput;
        string lastResult = "";

        Renderer body;
        Camera cam;
        GUIStyle labelStyle;

        public override void OnNetworkSpawn()
        {
            body = GetComponentInChildren<Renderer>();
            Card.OnValueChanged += OnCardChanged;

            if (IsServer)
            {
                // İlk kart: sunucu varsayılan bir ad verir. Herkes (sonradan gelenler de) bunu görür.
                var card = new PlayerCard { ColorIndex = (byte)(OwnerClientId % (ulong)Palette.Length) };
                card.Name.CopyFromTruncated($"Oyuncu {OwnerClientId}");
                Card.Value = card;
            }

            // Spawn anındaki değeri de uygula (OnValueChanged sadece SONRAKİ değişikliklerde çağrılır).
            OnCardChanged(default, Card.Value);

            if (IsOwner)
            {
                colorInput = Card.Value.ColorIndex;
                transform.position = new Vector3(Random.Range(-3f, 3f), 0.5f, -2f);
            }
        }

        public override void OnNetworkDespawn()
        {
            Card.OnValueChanged -= OnCardChanged;
        }

        void OnCardChanged(PlayerCard previous, PlayerCard current)
        {
            name = $"Player {OwnerClientId} – {current.Name}";
            body.material.color = Palette[current.ColorIndex % Palette.Length];
            if (!previous.Equals(default(PlayerCard)))
                Debug.Log($"[2.4] Oyuncu {OwnerClientId}: kart değişti {previous} → {current}");
        }

        // ---------- Sahibi: kartı gönder ----------

        void SendCard()
        {
            var card = new PlayerCard { ColorIndex = colorInput };
            // CopyFromTruncated: sığmayan kısmı keser, hata vermez. Kesildiyse Truncation döner.
            var result = card.Name.CopyFromTruncated(nameInput);
            lastResult = result == CopyError.Truncation
                ? $"Ad 29 bayta sığmadı, kesildi: \"{card.Name}\""
                : $"Gönderildi: {card}";
            SetCardRpc(card);
        }

        // KIR: kesmeden, doğrudan çevirmeye çalış.
        void SendCardBroken()
        {
            try
            {
                // Bu kurucu sığmayan yazıda ArgumentException fırlatır (editörde).
                var card = new PlayerCard { Name = new FixedString32Bytes(nameInput), ColorIndex = colorInput };
                lastResult = $"KIR: sığdı, gönderildi: {card}";
                SetCardRpc(card);
            }
            catch (System.ArgumentException e)
            {
                lastResult = "KIR: ArgumentException, kart GÖNDERİLMEDİ (Console'a bak)";
                Debug.LogException(e);
            }
        }

        // ---------- Sunucu: kontrol et ve yaz ----------

        [Rpc(SendTo.Server)]
        void SetCardRpc(PlayerCard card)
        {
            // Client'a güvenme (2.1): boş adı ve geçersiz renk numarasını düzelt.
            string trimmed = card.Name.ToString().Trim();
            if (trimmed.Length == 0) trimmed = $"Oyuncu {OwnerClientId}";
            card.Name.CopyFromTruncated(trimmed);
            card.ColorIndex = (byte)(card.ColorIndex % Palette.Length);

            if (card.Equals(Card.Value))
            {
                Debug.Log($"[2.4] Sunucu: oyuncu {OwnerClientId} aynı kartı gönderdi, değişiklik yok → ağa bir şey gitmez");
                return;
            }
            Card.Value = card;
        }

        // ---------- Hareket ve tuşlar ----------

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            // Yazı kutusuna yazarken WASD ile yürümesin, 'u' kır tuşu çalışmasın
            if (GUIUtility.keyboardControl == 0)
            {
                if (kb.uKey.wasPressedThisFrame) SendCardBroken();

                Vector3 dir = Vector3.zero;
                if (kb.wKey.isPressed) dir.z += 1f;
                if (kb.sKey.isPressed) dir.z -= 1f;
                if (kb.dKey.isPressed) dir.x += 1f;
                if (kb.aKey.isPressed) dir.x -= 1f;
                if (dir != Vector3.zero)
                    transform.position += dir.normalized * (speed * Time.deltaTime);
            }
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
            GUI.Box(new Rect(screen.x - 90, Screen.height - screen.y - 12, 180, 24),
                $"{Card.Value.Name}  (id {OwnerClientId})", labelStyle);
        }

        void DrawPanel()
        {
            GUILayout.BeginArea(new Rect(Screen.width - 380, 10, 370, 300), GUI.skin.box);
            GUILayout.Label("2.4 – Oyuncu adı (FixedString + INetworkSerializable)");

            // Butonlar ve yazı kutusu en üstte, sabit yerde (2.3'teki kayma hatası olmasın).
            var e = Event.current;
            // Yazı kutusundayken Enter = Gönder
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                && GUI.GetNameOfFocusedControl() == "NameField")
            {
                SendCard();
                GUIUtility.keyboardControl = 0;
                e.Use();
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("Ad:", GUILayout.Width(30));
            GUI.SetNextControlName("NameField");
            nameInput = GUILayout.TextField(nameInput, 60);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            for (byte i = 0; i < Palette.Length; i++)
            {
                string label = (i == colorInput ? "● " : "") + PaletteNames[i];
                if (GUILayout.Button(label)) colorInput = i;
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Gönder")) { SendCard(); GUIUtility.keyboardControl = 0; }

            int bytes = Encoding.UTF8.GetByteCount(nameInput);
            GUILayout.Label($"Bayt: {bytes} / 29  (harf: {nameInput.Length}){(bytes > 29 ? "  ← SIĞMAZ" : "")}");
            GUILayout.Label($"Şu anki kartın: {Card.Value}");
            if (lastResult.Length > 0) GUILayout.Label("Son: " + lastResult);
            GUILayout.Label("[U] KIR: kesmeden gönder (önce 29 bayttan uzun bir ad yaz)");
            GUILayout.Label("Yazarken WASD çalışmaz. Enter veya boş bir yere tıkla.");
            GUILayout.EndArea();

            // Hiçbir kontrolün almadığı tıklama = boş yere tıklandı → yazı kutusundan çık
            if (e.type == EventType.MouseDown) GUIUtility.keyboardControl = 0;
        }
    }
}
