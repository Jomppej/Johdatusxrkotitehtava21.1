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
    public InputActionReference doubleRotationToggle;
    bool grabbing = false;

    // Edellisen framen arvot (julkisia jotta toinen käsi pääsee käsiksi)
    [HideInInspector] public Vector3 previousPosition;
    [HideInInspector] public Quaternion previousRotation;

    private static bool doubleRotation = false;

    // Estää kahden käden logiikan ajamisen kahdesti samassa framessa
    private bool twoHandProcessedThisFrame = false;

    private void Start()
    {
        if (action != null)
            action.action.Enable();
        if (doubleRotationToggle != null)
            doubleRotationToggle.action.Enable();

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

        // Tuplarotaatio toggle
        if (doubleRotationToggle != null && doubleRotationToggle.action.WasPressedThisFrame())
        {
            doubleRotation = !doubleRotation;
            Debug.Log("Double rotation: " + doubleRotation);
        }

        grabbing = action.action.IsPressed();
        if (grabbing)
        {
            if (!grabbedObject)
            {
                grabbedObject = nearObjects.Count > 0 ? nearObjects[0] : otherHand.grabbedObject;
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
                    HandleTwoHandedGrab();
                }
                else
                {
                    HandleOneHandedGrab();
                }
            }
        }
        else if (grabbedObject)
        {
            grabbedObject = null;
        }

        previousPosition = transform.position;
        previousRotation = transform.rotation;
    }

    private void HandleOneHandedGrab()
    {
        Vector3 deltaPos = transform.position - previousPosition;
        Quaternion deltaRot = transform.rotation * Quaternion.Inverse(previousRotation);

        if (doubleRotation)
        {
            deltaRot.ToAngleAxis(out float angle, out Vector3 axis);
            if (axis != Vector3.zero)
                deltaRot = Quaternion.AngleAxis(angle * 2f, axis);
        }

        // Siirrä
        grabbedObject.position += deltaPos;

        // Pyöritä controllerin ympäri
        Vector3 offset = grabbedObject.position - transform.position;
        grabbedObject.position = transform.position + deltaRot * offset;

        // Pyöritä objektia
        grabbedObject.rotation = deltaRot * grabbedObject.rotation;
    }

    private void HandleTwoHandedGrab()
    {
        // Aja kahden käden logiikka vain kerran per frame
        if (otherHand.twoHandProcessedThisFrame) return;
        twoHandProcessedThisFrame = true;

        // Deltat molemmista käsistä
        Vector3 deltaPos1 = transform.position - previousPosition;
        Vector3 deltaPos2 = otherHand.transform.position - otherHand.previousPosition;

        // 1. Translaatio = keskiarvo molempien käsien delta-positioista
        Vector3 avgDeltaPos = (deltaPos1 + deltaPos2) / 2f;

        // 2. Rotaatio käsien välisen vektorin muutoksesta
        Vector3 prevHandVector = otherHand.previousPosition - previousPosition;
        Vector3 currHandVector = otherHand.transform.position - transform.position;

        Quaternion handVectorRot = Quaternion.identity;
        if (prevHandVector.sqrMagnitude > 0.0001f && currHandVector.sqrMagnitude > 0.0001f)
        {
            handVectorRot = Quaternion.FromToRotation(prevHandVector.normalized, currHandVector.normalized);
        }

        // 3. Controllerien omat rotaatiot (keskiarvo)
        Quaternion deltaRot1 = transform.rotation * Quaternion.Inverse(previousRotation);
        Quaternion deltaRot2 = otherHand.transform.rotation * Quaternion.Inverse(otherHand.previousRotation);
        Quaternion avgControllerRot = Quaternion.Slerp(deltaRot1, deltaRot2, 0.5f);

        // 4. Yhdistetty rotaatio
        Quaternion finalRot = handVectorRot * avgControllerRot;

        // Tuplarotaatio
        if (doubleRotation)
        {
            finalRot.ToAngleAxis(out float angle, out Vector3 axis);
            if (axis != Vector3.zero)
                finalRot = Quaternion.AngleAxis(angle * 2f, axis);
        }

        // 5. Sovella: käsien keskipiste on rotaation pivot
        Vector3 midpoint = (transform.position + otherHand.transform.position) / 2f;

        grabbedObject.position += avgDeltaPos;

        Vector3 offset = grabbedObject.position - midpoint;
        grabbedObject.position = midpoint + finalRot * offset;
        grabbedObject.rotation = finalRot * grabbedObject.rotation;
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