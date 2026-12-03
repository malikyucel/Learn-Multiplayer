using Unity.Netcode;
using UnityEngine;

namespace HostClientConnet
{
    public class PlayerConnetType : NetworkBehaviour
    {
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.T))
            {
                DebugRpc();
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void DebugRpc()
        {
            if (NetworkManager.Singleton.IsHost)
            {
                Debug.Log("Host mesage");
            }
            else if (NetworkManager.Singleton.IsClient)
            {
                Debug.Log("Client mesage");
            }
        }
    }
}
