# Kit Claude Code — Visite XR du Palais Jacques-Cœur

Bibliothèque de Skills, sous-agents et règles de projet pour concevoir une visite immersive **VR sur Meta Quest 3** avec Unity.

## Objectif du kit

Construire progressivement une expérience de visite comprenant :
- déplacement confortable en VR ;
- salles et objets 3D ;
- points d'intérêt et contenus historiques sourcés ;
- guide audio, avatar 3D et guide conversationnel IA ;
- français/anglais (extensible) ;
- tests, accessibilité et optimisation Quest 3.

> Ce kit est un cadre de travail pour Claude Code, pas un projet Unity complet. Il ne contient pas de modèle 3D du palais, de photos sous licence, ni de validation historique définitive.

## Stack de départ proposée

- Unity 6 LTS ou version Unity 6 validée par le projet.
- C#.
- Android Build Support avec SDK/NDK et OpenJDK fournis par Unity Hub.
- XR Plug-in Management + Unity OpenXR pour Meta Quest.
- XR Interaction Toolkit pour les interactions génériques, ou Meta XR Interaction SDK si une fonctionnalité Meta spécifique est nécessaire. Éviter de mélanger plusieurs systèmes d'interaction sans raison.
- URP, avec réglages mobiles et tests sur casque réel.
- Git + Git LFS pour les gros fichiers binaires si nécessaire.

Les versions des packages évoluent : vérifier leur compatibilité avec la version exacte de Unity avant installation. Ne pas installer automatiquement un package ou modifier les Player Settings sans demander confirmation.

## Installation

1. Décompresser le ZIP dans le dossier racine de ton projet Unity (ou copier le dossier `.claude` dans ce dossier).
2. Conserver `CLAUDE.md` à la racine du projet.
3. Ouvrir le dossier du projet dans un terminal puis lancer `claude`.
4. Dans Claude Code, demander : `Lis CLAUDE.md et le README.md, inspecte le projet sans rien modifier et propose un audit de démarrage Quest 3.`
5. Pour appeler un Skill manuellement, utiliser par exemple `/quest3-xr-setup`, `/palace-tour-design` ou `/historical-research`.
6. Les agents spécialisés sont déclarés dans `.claude/agents/`. Claude peut les déléguer automatiquement selon leur description ; on peut aussi demander explicitement leur intervention.

## Structure

```text
.
├── CLAUDE.md
├── README.md
├── .claude/
│   ├── skills/
│   │   ├── unity-architecture/
│   │   ├── quest3-xr-setup/
│   │   ├── xr-interactions-navigation/
│   │   ├── palace-environment-3d/
│   │   ├── historical-research/
│   │   ├── guided-tour-design/
│   │   ├── virtual-guide-avatar/
│   │   ├── conversational-ai-guide/
│   │   ├── audio-spatial-narration/
│   │   ├── xr-ui-accessibility/
│   │   ├── quest3-optimization/
│   │   └── xr-testing-release/
│   └── agents/
│       ├── unity-xr-architect.md
│       ├── quest3-performance-engineer.md
│       ├── heritage-researcher.md
│       ├── tour-experience-designer.md
│       ├── virtual-guide-engineer.md
│       └── xr-qa-reviewer.md
└── docs/
    ├── CONTENT_SCHEMA.md
    ├── HISTORICAL_SOURCE_REGISTER.md
    └── MILESTONES.md
```

## Première commande conseillée

```text
/quest3-xr-setup
Inspecte le projet et prépare une checklist de configuration Unity 6 + Meta Quest 3.
Ne modifie aucun fichier, n'installe aucun package et ne lance aucun build avant mon accord.
```

## Principes non négociables

1. **Exactitude patrimoniale :** ne jamais inventer une date, un usage de salle, un personnage, un décor ou un événement.
2. **Traçabilité :** chaque affirmation historique destinée au visiteur doit avoir une source, une référence et un niveau de confiance.
3. **Distinction visuelle :** signaler clairement ce qui est attesté, interprété ou reconstitué.
4. **Confort VR :** locomotion réglable, option téléportation, vignettage facultatif, hauteur et mode assis/debout configurables.
5. **Performance :** mesurer sur le Quest 3 réel ; ne pas se fier uniquement à Play Mode dans l'éditeur.
6. **Sécurité :** ne pas envoyer de données personnelles à un service IA sans nécessité, information et consentement appropriés.
7. **Pas d'action destructive :** pas de suppression, migration irréversible, achat, publication ou installation globale sans accord explicite.

## Sources de référence de départ

- Centre des monuments nationaux — histoire du palais : https://www.palais-jacques-coeur.fr/decouvrir/histoire-du-palais-jacques-caeur
- Meta — XR Plug-in Management / OpenXR : https://developers.meta.com/vr/documentation/unity/unity-xr-plugin/
- Meta — configuration Interaction SDK : https://developers.meta.com/vr/documentation/unity/unity-isdk-setup/
- Claude Code — Skills et agents : https://code.claude.com/docs/en/skills et https://code.claude.com/docs/en/sub-agents

Ces liens sont des points de départ. Vérifier les pages et versions actuelles au moment de développer.
