using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TutorialMessageTrigger : MonoBehaviour
{
    [Header("Message")]
    [SerializeField] private string label = "Tutorial";
    [SerializeField] [TextArea(2, 5)] private string content = "Messaggio tutorial";
    [SerializeField] private string playerTag = "Player";

    [Header("Behaviour")]
    [SerializeField] private bool showOnce = true;
    [SerializeField] private bool hideOnExit = false;

    private bool alreadyShown;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag))
            return;

        if (showOnce && alreadyShown)
            return;

        alreadyShown = true;
        TutorialHUDUI.Instance?.Show(label, content);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag))
            return;

        if (hideOnExit)
            TutorialHUDUI.Instance?.Hide();
    }
}
