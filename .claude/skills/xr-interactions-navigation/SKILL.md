---
name: xr-interactions-navigation
description: "Développe les interactions VR et la locomotion confortable sur Quest 3. À utiliser pour téléportation, ray interactors, saisie, hotspots et navigation."
---

# XR Interactions & Navigation

## Principes
- Téléportation activée par défaut.
- Rotation par paliers disponible ; rotation fluide facultative.
- Déplacement continu facultatif, vitesse réglable.
- Prévoir mode assis et réglage de hauteur.
- Ne jamais déplacer la caméra sans action ou consentement du visiteur.

## Procédure
1. Identifier le système d'interaction déjà installé.
2. Vérifier les bindings contrôleurs Quest et les profils OpenXR.
3. Définir interactions : pointeur/ray, sélection, validation, retour, pause, recentrage.
4. Concevoir un hotspot réutilisable avec feedback visuel, audio et état de sélection.
5. Utiliser des couches et filtres d'interaction cohérents.
6. Prévenir les collisions involontaires et les téléportations dans les murs, escaliers ou zones interdites.
7. Fournir un mode confort avec vignettage optionnel pendant locomotion continue.
8. Ajouter tutoriel de commandes et aide toujours accessible.
9. Tester à hauteur réelle et avec différentes morphologies/utilisations.

## Critères d'acceptation
- Le visiteur peut commencer, se déplacer, interagir, revenir en arrière et quitter.
- Aucun hotspot ne bloque le déplacement.
- Le visiteur ne peut pas se téléporter hors des zones autorisées.
- Les interactions essentielles sont réalisables avec contrôleurs ; mains en option si supportées.
