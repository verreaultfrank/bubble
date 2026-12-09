using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class BulletController : NetworkBehaviour
{

    private Vector3 currentPosition = Vector3.zero;
    private Quaternion currentRotation = Quaternion.identity;

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    private void SyncPositionClientRpc(Vector3 positionToSync) {
        currentPosition = positionToSync;
    }

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    private void SyncRotationClientRpc(Quaternion rotationToSync) {
        currentRotation = rotationToSync;
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    void Update() {
        //Update the posisitions for the different clients
        if (IsServer) {
            SyncPositionClientRpc(this.transform.position);
            SyncRotationClientRpc(this.transform.rotation);
        }
    }

    private void LateUpdate() {
        if (!IsServer) {
            this.transform.position = currentPosition;
            this.transform.rotation = currentRotation;
        }
    }
}
