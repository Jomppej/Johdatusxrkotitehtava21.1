using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CustomGrab : MonoBehaviour
{
    CustomGrab otherHand = null;
    public List<Transform> nearObjects = new List<Transform>();
    public Transform grabbedObject = null;
    public InputActionReference action;
    bool grabbing = false;

    [HideInInspector] public Vector3 previousPosition;
    [HideInInspector] public Quaternion previousRotation;

    private bool twoHandProcessedThisFrame = false;

    private void Start()
    {
        if (action != null)
            action.action.Enable();

        foreach (CustomGrab c in transform.parent.GetComponentsInChildren<CustomGrab>())
        {
            if (c != this)
                otherHand = c;
        }

        previousPosition = transform.position;
        previousRotation = transform.rotation;
    }

    void Update()
    {
        if (action == null) return;

        twoHandProcessedThisFrame = false;

        grabbing = action.action.IsPressed();

        if (grabbing)
        {
            if (!grabbedObject)
            {
                if (nearObjects.Count > 0)
                    grabbedObject = nearObjects[0];
                else if (otherHand != null && otherHand.grabbedObject != null)
                    grabbedObject = otherHand.grabbedObject;

                previousPosition = transform.position;
                previousRotation = transform.rotation;
            }

            if (grabbedObject)
            {
                bool bothHands = otherHand != null
                    && otherHand.grabbedObject == grabbedObject
                    && otherHand.grabbing;

                if (bothHands)
                {
                    if (otherHand.twoHandProcessedThisFrame) goto End;
                    twoHandProcessedThisFrame = true;

                    Vector3 deltaPos1 = transform.position - previousPosition;
                    Vector3 deltaPos2 = otherHand.transform.position - otherHand.previousPosition;
                    Vector3 avgDeltaPos = (deltaPos1 + deltaPos2) / 2f;

                    Vector3 prevVec = otherHand.previousPosition - previousPosition;
                    Vector3 currVec = otherHand.transform.position - transform.position;

                    Quaternion combinedRot = Quaternion.identity;

                    if (prevVec.sqrMagnitude > 0.0001f && currVec.sqrMagnitude > 0.0001f)
                    {
                        Vector3 prevUp = (previousRotation * Vector3.up + otherHand.previousRotation * Vector3.up).normalized;
                        Vector3 currUp = (transform.rotation * Vector3.up + otherHand.transform.rotation * Vector3.up).normalized;

                        Quaternion prevFrame = Quaternion.LookRotation(prevVec, prevUp);
                        Quaternion currFrame = Quaternion.LookRotation(currVec, currUp);

                        combinedRot = currFrame * Quaternion.Inverse(prevFrame);
                    }

                    Vector3 midpoint = (transform.position + otherHand.transform.position) / 2f;

                    grabbedObject.position += avgDeltaPos;
                    Vector3 offset = grabbedObject.position - midpoint;
                    grabbedObject.position = midpoint + combinedRot * offset;
                    grabbedObject.rotation = combinedRot * grabbedObject.rotation;
                }
                else
                {
                    Vector3 deltaPos = transform.position - previousPosition;
                    Quaternion deltaRot = transform.rotation * Quaternion.Inverse(previousRotation);

                    grabbedObject.position += deltaPos;
                    Vector3 offset = grabbedObject.position - transform.position;
                    grabbedObject.position = transform.position + deltaRot * offset;
                    grabbedObject.rotation = deltaRot * grabbedObject.rotation;
                }
            }
        }
        else if (grabbedObject)
        {
            grabbedObject = null;
        }

        End:
        previousPosition = transform.position;
        previousRotation = transform.rotation;
    }

    private void OnTriggerEnter(Collider other)
    {
        Transform t = other.transform;
        if (t && t.tag.ToLower() == "grabbable")
            nearObjects.Add(t);
    }

    private void OnTriggerExit(Collider other)
    {
        Transform t = other.transform;
        if (t && t.tag.ToLower() == "grabbable")
            nearObjects.Remove(t);
    }
}