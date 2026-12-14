using NUnit.Framework.Constraints;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;

public class ClimbingController : MonoBehaviour
{
    [SerializeField] XROrigin xrOrigin;

    [SerializeField] TextMeshProUGUI debugLabel;
    [SerializeField] Transform mainCamera;
    float timerSnapping = 10.0f;

    [SerializeField] Transform[] hands;
    LayerMask terrainLayer;

    [SerializeField] CharacterController playerController;
    [SerializeField] GravityProvider gravityProvider;

    HashSet<Transform> grabbingHands;
    HashSet<Rigidbody> grabbedObjects;
    Dictionary<Transform, Vector3> lastKnownPos;

    void Start()
    {
        grabbingHands = new HashSet<Transform>();
        grabbedObjects = new HashSet<Rigidbody>();
        lastKnownPos = new Dictionary<Transform, Vector3>();

        terrainLayer = LayerMask.GetMask("Terrain");
    }

    void FixedUpdate()
    {
        GrabbingMotion();
        StopClimbingMotion();
    }

    private void LateUpdate()
    {
        UpdateHandPos();
    }

    // Keep track of hands and objects that are grabbing/grabbed
    public void SelectEntered(SelectEnterEventArgs args)
    {
        Transform hand = args.interactorObject.transform;
        Transform obj = args.interactableObject.transform;

        grabbingHands.Add(hand);

        if(obj.GetComponent<Rigidbody>() != null)
        {
            grabbedObjects.Add(obj.GetComponent<Rigidbody>());
        }
        else
        {
            var parentRb = obj.transform.parent.GetComponent<Rigidbody>();
            if(parentRb != null)
            {
                grabbedObjects.Add(parentRb);
            }
        }

        lastKnownPos[hand] = hand.position;
        gravityProvider.gameObject.SetActive(false);
    }

    public void SelectExit(SelectExitEventArgs args)
    {
        Transform hand = args.interactorObject.transform;
        Transform obj = args.interactableObject.transform;

        grabbingHands.Remove(hand);
        if (obj.GetComponent<Rigidbody>() != null)
        {
            grabbedObjects.Remove(obj.GetComponent<Rigidbody>());
        }
        else
        {
            var parentRb = obj.transform.parent.GetComponent<Rigidbody>();
            if (parentRb != null)
            {
                grabbedObjects.Remove(parentRb);
            }
        }

        if (grabbingHands.Count == 0)
        {
            gravityProvider.gameObject.SetActive(true);
        }
    }

    void GrabbingMotion()
    {
        if (grabbingHands.Count >= 1)
        {
            // Climbing with both hands now
            Vector3 playerVelocity = new Vector3(0, 0, 0);

            foreach (Transform hand in grabbingHands)
            {
                Vector3 diff = hand.transform.position - lastKnownPos[hand];
                //Debug.Log(diff);
                diff /= grabbingHands.Count; // If grabbing with both hands, make sure each contributes 50%
                playerVelocity += -2 * diff;
            }

            // Apply grabbed object motion, like moving ropes to player
            foreach (Rigidbody rb in grabbedObjects)
            {
                playerVelocity += rb.linearVelocity * Time.deltaTime;
                Debug.Log($"velocity: {rb.linearVelocity}");
                playerVelocity /= grabbedObjects.Count;
            }

            playerController.Move(playerVelocity);
        }
    }

    void StopClimbingMotion()
    {
        timerSnapping -= Time.deltaTime;
        if (timerSnapping > 0)
        {
            return;
        }

        Vector3 downDir = new Vector3(0, -1, 0);

        debugLabel.text = "";
        foreach (Transform hand in hands)
        {
            RaycastHit hit;
            bool found = Physics.Raycast(hand.position, downDir, out hit, 0.4f, terrainLayer);

            debugLabel.text += hit.normal + "\n";

            if (found && hit.normal.y > 0.95)
            {
                // Snap player position
                debugLabel.text += "hit!\n";
                xrOrigin.MoveCameraToWorldLocation(hit.point + new Vector3(0, 1.7f, 0) + mainCamera.forward * 0.5f);
            }
        }
    }

    void UpdateHandPos()
    {
        foreach(Transform hand in grabbingHands)
        {
            lastKnownPos[hand] = hand.transform.position;
        }
    }
}
