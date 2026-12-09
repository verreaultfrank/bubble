using UnityEngine;
using System.Collections;
using Unity.Netcode;

public class Press_Space_To_Fire : NetworkBehaviour {
    //Drag in the Bullet Emitter from the Component Inspector.
    private FireGun bulletEmitter;

    private GameObject World;

    protected JoyButton1 joyButton1;


    // Use this for initialization
    void Start()
    {
        bulletEmitter = gameObject.GetComponent("Winchesters") as FireGun;

        World = GameObject.FindGameObjectWithTag("World");

        joyButton1 = FindObjectOfType<JoyButton1>();
    }

    // Update is called once per frame
    void Update()
    {
        if (!IsLocalPlayer)
            return;

        FireBulletEmitter();
    }

    void FireBulletEmitter() {
        float fireTime = Time.time;
        if ((Input.GetKeyDown("space") || (joyButton1 != null && joyButton1.Pressed)) && IsLocalPlayer) {
            bulletEmitter.FireServerRpc();
        }
    }
}