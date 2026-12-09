using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

abstract public class Bubble : ServerGameObject {
    public float currentSpotlightRange = 0;

    protected AudioSource audioSource;
    protected Rigidbody rb;

    public AudioClip explosionSound;

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    protected void SyncSpotlightRangeClientRpc(float spotlightRangeToSync) {
        currentSpotlightRange = spotlightRangeToSync;
    }

    protected void Start() {
        audioSource = GameObject.FindObjectsOfType(typeof(AudioSource))[0] as AudioSource;

        if (IsServer) {
            //grassMaker = new GrassMaker(grassBrand);


            rb = this.GetComponent<Rigidbody>();

            //Todo les enfants doivent se disperser en fonction de l'endroit de l'impact entre la munition et la boule parente
            if (this.tag == "Bubble") {
                rb.AddForce(new Vector3(150, 0, 150));
            } else if (this.tag == "Child1") {
                rb.AddForce(new Vector3(-150, 100, 150));
            } else {
                rb.AddForce(new Vector3(150, 100, -150));
            }
        }
    }

    protected void Start(Vector3 push) {
        if (IsServer) {
            rb = GetComponent<Rigidbody>();
            rb.AddForce(push);
        }
    }

    // Update is called once per frame
    protected void Update() {
        //Update the posisitions for the different clients
        if (IsServer) {
            SyncPositionClientRpc(this.transform.position);
            SyncRotationClientRpc(this.transform.rotation);
            SyncScaleClientRpc(this.transform.localScale);
            SyncSpotlightRangeClientRpc(this.GetComponentInChildren<Light>().range);
        }
    }

    protected void LateUpdate() {
        if (!IsServer) {
            this.transform.position = currentPosition;
            this.transform.rotation = currentRotation;
            this.transform.localScale = currentScale;
            this.GetComponentInChildren<Light>().range = currentSpotlightRange;
        }
    }


    protected int findEmptyLayer() {
        GameObject[] goArray = FindObjectsOfType(typeof(GameObject)) as GameObject[];
        List<int> layerList = new List<int>();
        for (int i = 0; i < goArray.Length; i++) {
            if (goArray[i].layer != 0) {
                layerList.Add(i);
            }
        }

        layerList.Sort();

        return layerList[layerList.Count - 1] + 1;
    }
}