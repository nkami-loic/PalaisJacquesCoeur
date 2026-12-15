using TMPro;
using UnityEngine;

/// Bulle d'informations en monde (tableaux, objets) : titre, credit, texte, en francais ou en anglais.
/// Elle se tourne vers le visiteur et se ferme s'il s'eloigne.
public class InfoBubble : MonoBehaviour
{
    public TMP_Text title, credit, body;
    public string titleFr, titleEn, creditFr, creditEn, bodyFr, bodyEn;
    public Transform head;
    /// Si renseigne, la bulle flotte au-dessus de cet objet (objet tenu en main).
    public Transform follow;
    public float followHeight = 0.22f;
    public float maxDistance = 4.5f;

    static InfoBubble open;
    float closeDistance;
    Vector3 baseScale;
    bool scaled;
    public bool Visible => gameObject.activeSelf;

    public void Toggle()
    {
        if (Visible) Hide(); else Show();
    }

    public void Show()
    {
        if (open != null && open != this) open.Hide();
        open = this;
        if (title != null) title.text = VisitSettings.T(titleFr, titleEn);
        if (credit != null) credit.text = VisitSettings.T(creditFr, creditEn);
        if (body != null) body.text = VisitSettings.T(bodyFr, bodyEn);
        gameObject.SetActive(true);
        // Ouverte de loin (rayon de la manette) : elle ne se ferme que si l'on s'eloigne encore.
        closeDistance = maxDistance;
        if (head != null) closeDistance = Mathf.Max(maxDistance, Vector3.Distance(head.position, transform.position) + 1.5f);
        Place();
    }

    public void Hide()
    {
        if (open == this) open = null;
        gameObject.SetActive(false);
    }

    void LateUpdate() => Place();

    /// Lisibilite : au-dela de 1,6 m la bulle grandit, pour que le texte garde la meme taille apparente.
    void ScaleForDistance(float distance)
    {
        if (!scaled) { baseScale = transform.localScale; scaled = true; }
        transform.localScale = baseScale * Mathf.Clamp(distance / 1.6f, 1f, 2.2f);
    }

    void Place()
    {
        if (follow != null) transform.position = follow.position + Vector3.up * followHeight;
        if (head == null) return;
        var away = transform.position - head.position;
        if (follow == null && away.magnitude > closeDistance) { Hide(); return; }
        ScaleForDistance(away.magnitude);
        away.y = 0;
        if (away.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(away);
    }
}
