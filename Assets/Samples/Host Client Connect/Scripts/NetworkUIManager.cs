using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace HostClientConnet
{
    public class NetworkUIManager : MonoBehaviour
    {
            public Button Host;
            public Button Client;
            

            void Awake()
            {
                Host.onClick.AddListener(OnHostButtonClicked);
                Client.onClick.AddListener(OnClientButtonClicked);
            }

            void OnHostButtonClicked() => NetworkManager.Singleton.StartHost();

            void OnClientButtonClicked() => NetworkManager.Singleton.StartClient();
    }
}

