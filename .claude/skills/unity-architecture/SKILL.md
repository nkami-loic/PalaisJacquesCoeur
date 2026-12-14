---
name: unity-architecture
description: "Conçoit et maintient l'architecture C# d'un projet Unity. À utiliser pour structurer les scènes, systèmes, données, prefabs, ScriptableObjects et conventions du projet."
---

# Unity Architecture Specialist

## Objectif
Produire une architecture Unity maintenable pour la visite VR, sans sur-ingénierie.

## Procédure
1. Inspecter version Unity, packages, scènes, asmdefs, conventions et code existants.
2. Décrire les responsabilités et dépendances avant de créer des scripts.
3. Séparer au minimum :
   - `TourContent` : données descriptives ;
   - `TourFlow` : progression et étapes ;
   - `XRInteraction` : sélection et interaction ;
   - `GuidePresentation` : avatar, audio, UI ;
   - `AIIntegration` : appels réseau facultatifs ;
   - `Infrastructure` : configuration et services transverses.
4. Employer ScriptableObjects pour les données éditoriales réutilisables ; sérialisation claire et versionnable.
5. Utiliser interfaces pour les contrats utiles (`ITourGuide`, `IAudioNarration`, `IHistoricalSourceProvider`), pas pour chaque classe.
6. Limiter les dépendances directes entre systèmes. Préférer événements C# typés ou références explicites contrôlées.
7. Définir les états et transitions de visite ; gérer pause, reprise, sortie et chargement.
8. Ajouter tests EditMode/PlayMode quand pertinent.
9. Documenter les décisions d'architecture importantes.

## Qualité
- Pas de logique métier dans `Update()` si un événement ou une coroutine convient.
- Pas de `FindObjectOfType` répété à l'exécution.
- Éviter les allocations dans les boucles fréquentes.
- Ne pas créer de système DI complexe sans besoin.
- Ne jamais écraser une architecture existante sans expliquer les bénéfices et risques.

## Livrables
Schéma des systèmes, fichiers C# proposés, dépendances, plan de migration et tests.
