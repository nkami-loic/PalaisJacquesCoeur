---
name: xr-testing-release
description: "Teste, valide et prépare une build Android/Quest 3 de visite VR. À utiliser pour QA, tests fonctionnels, confort et release."
---

# XR Testing & Release

## Matrice de tests
- Installation, lancement, permissions et sortie.
- Tracking tête/contrôleurs, perte de tracking et recentrage.
- Téléportation, collisions, limites de déplacement.
- Hotspots, menus, pause, reprise et progression.
- Narration, sous-titres, langues et volume.
- Avatar, réponses IA, mode hors ligne et timeouts.
- Mode assis, confort, lisibilité et accessibilité.
- Sessions longues, chauffe, mémoire et stabilité.
- Reprise après suspension et changement d'application.

## Processus
1. Définir critères d'acceptation.
2. Tester Editor avec simulateur XR si disponible.
3. Tester ensuite sur Quest 3 réel.
4. Consigner appareil, version système, build, étapes, résultat et sévérité.
5. Bloquer release si crash, perte de progression, navigation dangereuse ou erreur patrimoniale critique.
6. Générer build de release seulement après validation et accord.

## Rapport de bug
Titre, environnement, préconditions, étapes, résultat attendu, résultat obtenu, fréquence, sévérité, capture/logs.

## Release
Vérifier identité de package, version, permissions, signature, confidentialité, droits des assets et procédure de rollback.
