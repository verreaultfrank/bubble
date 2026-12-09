using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class ObjectSpawner : NetworkBehaviour
{
    public GameObject bouncingBubble;

    public override void OnNetworkSpawn() {
        Spawn();
    }

    private void Spawn() {
        if (IsServer) {
            GameObject child1 = GameObject.Instantiate(bouncingBubble, new Vector3(10, 39, 3.5f), new Quaternion());
            child1.GetComponent<NetworkObject>().Spawn();
        }
    }
}
