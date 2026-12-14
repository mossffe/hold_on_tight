using UnityEngine;

public class BridgeSnapScript : MonoBehaviour
{
    [SerializeField] Transform hinge;

    public void Snap()
    {
        var hj = hinge.GetComponent<HingeJoint>();
        
        if(hj is not null)
        {
            Destroy(hj);
        }
    }
}
