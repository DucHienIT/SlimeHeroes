using UnityEngine;

public class BallPusher : MonoBehaviour
{
    public float force;

    private void OnTriggerStay(Collider other)
    {
        other.GetComponent<Rigidbody>().AddForce(Vector3.down * force);
    }
}
