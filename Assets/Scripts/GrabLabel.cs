using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// Quand on prend un objet de la table, une etiquette dit ce que c'est ; elle disparait apres l'avoir pose.
[RequireComponent(typeof(XRGrabInteractable))]
public class GrabLabel : MonoBehaviour
{
    public InfoBubble bubble;
    [SerializeField] float lingerAfterDrop = 2f;

    XRGrabInteractable grab;
    Coroutine hiding;

    void Awake() => grab = GetComponent<XRGrabInteractable>();
    void OnEnable() { grab.selectEntered.AddListener(OnGrab); grab.selectExited.AddListener(OnDrop); }
    void OnDisable() { grab.selectEntered.RemoveListener(OnGrab); grab.selectExited.RemoveListener(OnDrop); }

    void OnGrab(SelectEnterEventArgs a)
    {
        if (hiding != null) StopCoroutine(hiding);
        if (bubble != null) bubble.Show();
    }

    void OnDrop(SelectExitEventArgs a)
    {
        if (bubble != null && isActiveAndEnabled) hiding = StartCoroutine(HideLater());
    }

    IEnumerator HideLater()
    {
        yield return new WaitForSeconds(lingerAfterDrop);
        bubble.Hide();
    }
}
