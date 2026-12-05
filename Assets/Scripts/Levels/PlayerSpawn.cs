using UnityEngine;

// Level entry point. When the level starts, moves the object tagged "Players" here.
public class PlayerSpawn : MonoBehaviour
{
    void Start()
    {
        var player = GameObject.FindGameObjectWithTag("Players");
        if (player == null) return;

        // CharacterController overwrites a teleport unless it is off for the move.
        var cc = player.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        player.transform.SetPositionAndRotation(transform.position, transform.rotation);
        if (cc) cc.enabled = true;

        var rb = player.GetComponent<Rigidbody>();
        if (rb && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        Physics.SyncTransforms();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.5f);
        Gizmos.DrawRay(transform.position + Vector3.up, transform.forward * 1.5f);
    }
}
