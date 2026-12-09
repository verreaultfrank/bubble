using UnityEngine;
using Unity.Netcode;

public abstract class MeleeWeapon : NetworkBehaviour {
    [ServerRpc]
    public void HitServerRpc() {
        CmdHit();
    }

    public abstract void CmdHit();
}
