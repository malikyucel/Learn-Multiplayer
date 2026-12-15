using UnityEngine;

namespace Learn.Module03
{
    // Ders 3.4 (KIR): Ağsız top. Sıradan Rigidbody, NetworkObject YOK.
    // Her bilgisayar bu topun fiziğini KENDİSİ hesaplar ve kimseye söylemez.
    // Oyuncular ona farklı zamanlarda, farklı yerlerden çarpar → her pencerede başka yerde durur.
    [RequireComponent(typeof(Rigidbody))]
    public class LocalBall : MonoBehaviour
    {
        public static LocalBall Instance { get; private set; }

        public Rigidbody Body { get; private set; }
        Vector3 startPos;

        void Awake()
        {
            Instance = this;
            Body = GetComponent<Rigidbody>();
            startPos = transform.position;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetHere()
        {
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.position = startPos;
            transform.position = startPos;
        }
    }
}
