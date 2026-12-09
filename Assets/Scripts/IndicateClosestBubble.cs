using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class IndicateClosestBubble : NetworkBehaviour
{
    private Rigidbody player;
    private GameObject world;
    public float indicatorHeight;
    private GameObject indicator;


    // Start is called before the first frame update
    void Start() {
        if (!IsLocalPlayer)
            return;

        world = GameObject.FindGameObjectWithTag("World");
        player = this.gameObject.GetComponent("Rigidbody") as Rigidbody;
        indicator = GameObject.FindGameObjectWithTag("ClosestBubbleIndicator");
    }

    // Update is called once per frame
    void Update()
    {
        if (!IsLocalPlayer)
            return;

        float maxDistance = float.MaxValue;
        BouncingBubble[] lstBubble = FindObjectsOfType<BouncingBubble>();
        BouncingBubble theChosenOne = null;

        foreach (BouncingBubble bubble in lstBubble) {
            float distToBubble = (player.position - bubble.transform.position).magnitude;
            if (maxDistance > distToBubble) {
                maxDistance = distToBubble;
                theChosenOne = bubble;
            }
        }

        if (theChosenOne != null) {
            float distToChosenOne = (player.position - theChosenOne.transform.position).magnitude;

            if (distToChosenOne > 20) {
                indicator.SetActive(true);
                var worldToPlayerUnit = (player.transform.position - world.transform.position).normalized;
                var worldTotheChosenOneUnit = (theChosenOne.transform.position - world.transform.position).normalized;

                //On bouge la camera vers le joueur comme si les deux etait a la meme distance du centre du monde. On le bouge de la difference entre la distance entre les deux et le maximumDist
                Vector3 slerpChosenOneToPlayer = Vector3.Slerp(worldToPlayerUnit * indicatorHeight, worldTotheChosenOneUnit * indicatorHeight, 0.08f);

                // Forward = straight out from the planet, up = along the surface toward the bubble.
                // Both are relative to the player, so no world axis (and no pole) is special.
                Vector3 towardBubble = Vector3.ProjectOnPlane(theChosenOne.transform.position - player.position, worldToPlayerUnit);
                if (towardBubble.sqrMagnitude < 0.0001f) // bubble exactly on the opposite side: every way is equally short, keep the last one
                    towardBubble = indicator.transform.up;
                indicator.transform.rotation = Quaternion.LookRotation(worldToPlayerUnit, towardBubble);
                indicator.transform.position = slerpChosenOneToPlayer;
            } else {
                indicator.transform.position = player.position;
                indicator.SetActive(false);
            }
        }
    }
}
