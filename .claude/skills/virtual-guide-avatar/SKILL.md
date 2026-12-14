---
name: virtual-guide-avatar
description: "Conçoit l'avatar 3D et son comportement d'accompagnateur VR. À utiliser pour animation, présence, synchronisation labiale et indications de visite."
---

# Virtual Guide Avatar

## Objectif
Créer un accompagnateur accueillant, non intrusif et performant sur Quest 3.

## Étapes
1. Définir le rôle narratif et la personnalité sans prétendre être un personnage historique réel.
2. Choisir avatar stylisé ou réaliste selon budget, licences et performance.
3. Définir états : idle, greeting, speaking, pointing, listening, thinking, unavailable.
4. Utiliser Animator avec transitions explicites et paramètres documentés.
5. Synchroniser voix et animation ; lip-sync seulement si le pipeline le permet.
6. Faire pointer l'avatar vers un hotspot sans imposer de mouvement caméra.
7. Positionner l'avatar dans le champ de vision sans masquer les œuvres ni les passages.
8. Prévoir désactivation de l'avatar et mode audio seul.
9. Optimiser mesh, matériaux, rig et animations pour Quest 3.

## Sécurité narrative
L'avatar doit se présenter comme guide virtuel contemporain. Il ne doit pas faire passer une reconstitution vocale pour un témoignage historique authentique.

## Livrables
Machine à états, contrôleur d'animation, contrat d'événements et checklist de performance.
