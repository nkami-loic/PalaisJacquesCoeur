using UnityEngine;

/// On applaudit les musiciens (viser + gachette) : toute la galerie joue avec plus d'entrain.
public class MusicianCheer : MonoBehaviour
{
    public Sway[] players;
    [SerializeField] float seconds = 8f;

    public void Cheer() { foreach (var p in players) if (p) p.Boost(seconds); }
}
