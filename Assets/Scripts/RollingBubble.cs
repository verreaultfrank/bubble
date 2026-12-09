using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class RollingBubble : Bubble {
    private void OnTriggerEnter(Collider collider) {
        if (!IsServer)
            return;

        if (collider.gameObject.tag == "PlayerSword")
            OnCollisionWithSword(collider);
    }

    private void OnCollisionWithSword(Collider collider) {
        audioSource.PlayOneShot(explosionSound);
        NetworkObject.Despawn();
    }

}
