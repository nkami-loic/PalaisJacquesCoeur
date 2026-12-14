using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;

/// Ouverture en realite mixte (Quest) : la visite commence dans la piece du visiteur (passthrough).
/// Un portail dore s'ouvre devant lui sur la nuit de 1450 ; il le traverse (ou appuie sur la gachette)
/// et le palais apparait tout autour. Sur PC, ou si le passthrough manque, la visite demarre directement.
public class PortalIntro : MonoBehaviour
{
    public Camera cam;
    public GameObject[] palace;
    public Transform portal;
    public AudioSource sound;
    public ARCameraManager passthrough;
    public ARSession session;
    /// Sol invisible pendant la phase dans la piece (le sol du palais est cache : sans lui, le visiteur tomberait).
    public Collider roomFloor;
    [SerializeField] float distance = 1.8f;
    [SerializeField] float radius = 0.9f;

    InputAction enter;
    Color background;
    bool waiting;

    /// Vrai tant que le visiteur est encore dans sa piece.
    public bool Waiting => waiting;

    void Awake()
    {
        enter = new InputAction("Portail", InputActionType.Button);
        enter.AddBinding("<XRController>/triggerPressed");
        enter.AddBinding("<Keyboard>/p");
        portal.gameObject.SetActive(false);
    }

    void OnDestroy() => enter.Dispose();

    IEnumerator Start()
    {
        if (!Application.isMobilePlatform || !VisitSettings.MixedRealityPortal) { Skip(); yield break; }
        if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
            yield return ARSession.CheckAvailability();
        if (ARSession.state == ARSessionState.Unsupported) { Skip(); yield break; }
        Begin();
        yield return null; // laisse le suivi de la tete demarrer
        yield return null;
        PlacePortal();
        portal.gameObject.SetActive(true);
        waiting = true;
        enter.Enable();
    }

    /// Ouvre le passthrough et cache le palais (public pour les tests sur PC).
    public void Begin()
    {
        if (roomFloor != null) roomFloor.enabled = true;
        foreach (var g in palace) g.SetActive(false);
        background = cam.backgroundColor;
        cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = false; // le post-traitement masquerait la piece
        if (session != null) session.enabled = true;
        if (passthrough != null) passthrough.enabled = true;
    }

    public void PlacePortal()
    {
        var head = cam.transform;
        var fwd = head.forward; fwd.y = 0;
        if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
        fwd.Normalize();
        portal.position = head.position + fwd * distance + Vector3.down * 0.15f;
        portal.rotation = Quaternion.LookRotation(fwd, Vector3.up);
    }

    void Update()
    {
        if (!waiting) return;
        var local = portal.InverseTransformPoint(cam.transform.position);
        bool through = Mathf.Abs(local.z) < 0.3f && new Vector2(local.x, local.y / 1.25f).magnitude < radius;
        if (through || enter.WasPressedThisFrame()) StartCoroutine(Cross());
    }

    IEnumerator Cross()
    {
        waiting = false;
        enter.Disable();
        if (sound != null) sound.Play();
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.6f) { HeadClipFade.Extra = t; yield return null; }
        HeadClipFade.Extra = 1;
        Skip();
        yield return new WaitForSecondsRealtime(0.4f);
        for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 1.4f) { HeadClipFade.Extra = t; yield return null; }
        HeadClipFade.Extra = 0;
    }

    /// Le palais apparait, le passthrough s'eteint.
    void Skip()
    {
        waiting = false;
        if (passthrough != null) passthrough.enabled = false;
        if (session != null) session.enabled = false;
        if (cam.backgroundColor.a < 0.5f) cam.backgroundColor = background;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        portal.gameObject.SetActive(false);
        foreach (var g in palace) g.SetActive(true);
        if (roomFloor != null) roomFloor.enabled = false;
    }
}
