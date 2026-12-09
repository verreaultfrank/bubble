using UnityEngine;
using Unity.Netcode;

public abstract class FireGun : NetworkBehaviour {
    [ServerRpc]
    public void FireServerRpc() {
        CmdFire();
    }

    public abstract void CmdFire();
}