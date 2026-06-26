using System.Collections;
using UnityEngine;

public class BossDoorController : MonoBehaviour
{
    [SerializeField] private Transform hinge;
    [SerializeField] private float openAngle = 110f;
    [SerializeField] private float openDuration = 0.5f;
    [SerializeField] private int openDirection = 1;

    private bool isUnlocked;
    private bool isOpen;
    private bool isMoving;

    private Quaternion closedRotation;
    private Quaternion openRotation;

    private void Awake()
    {
        if (hinge == null)
            hinge = transform;

        closedRotation = hinge.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle * openDirection, 0f);
    }

    public void UnlockAndOpen()
    {
        if (isUnlocked)
            return;

        isUnlocked = true;
        StartCoroutine(OpenDoor());
    }

    private IEnumerator OpenDoor()
    {
        if (isOpen || isMoving)
            yield break;

        isMoving = true;

        Quaternion startRotation = hinge.localRotation;
        float elapsed = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / openDuration;
            t = t * t * (3f - 2f * t);

            hinge.localRotation = Quaternion.Slerp(startRotation, openRotation, t);
            yield return null;
        }

        hinge.localRotation = openRotation;
        isOpen = true;
        isMoving = false;
    }
}
