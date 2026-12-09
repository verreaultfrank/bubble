using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

abstract public class ServerGameObject : NetworkBehaviour {
    public Vector3 currentPosition = Vector3.zero;
    public Quaternion currentRotation = Quaternion.identity;
    public Vector3 currentScale;

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    protected void SyncPositionClientRpc(Vector3 positionToSync) {
        currentPosition = positionToSync;
    }

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    protected void SyncRotationClientRpc(Quaternion rotationToSync) {
        currentRotation = rotationToSync;
    }

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    protected void SyncScaleClientRpc(Vector3 scaleToSync) {
        currentScale = scaleToSync;
    }
}