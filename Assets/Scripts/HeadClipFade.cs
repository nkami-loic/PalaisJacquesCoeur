using UnityEngine;
using UnityEngine.UI;

/// Si la tete du visiteur entre dans un mur (en se penchant), la vue s'assombrit :
/// on ne voit jamais l'interieur ou l'envers du decor.
public class HeadClipFade : MonoBehaviour
{
    public Image veil;
    [SerializeField] float radius = 0.1f;
    [SerializeField] float fadeSpeed = 6f;

    /// Fondu au noir demande par une transition (portail), en plus de celui des murs.
    public static float Extra;

    readonly Collider[] hits = new Collider[8];
    float alpha;

    void LateUpdate()
    {
        bool inside = false;
        int n = Physics.OverlapSphereNonAlloc(transform.position, radius, hits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n && !inside; i++)
        {
            var c = hits[i];
            // Le corps du visiteur et les objets qu'on peut saisir ne comptent pas.
            if (c is CharacterController || c.attachedRigidbody != null) continue;
            inside = true;
        }
        alpha = Mathf.MoveTowards(alpha, inside ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
        float a = Mathf.Max(alpha, Extra);
        veil.color = new Color(0, 0, 0, a);
        veil.enabled = a > 0.001f;
    }
}
