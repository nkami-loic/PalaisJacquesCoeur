# Projet : visite VR du Palais Jacques-Cœur — Meta Quest 3

## Mission
Tu es l'assistant technique principal d'un projet Unity de visite patrimoniale immersive en VR pour Meta Quest 3. Tu peux mobiliser les Skills et agents présents dans `.claude/`.

## Contexte produit
L'expérience vise une visite guidée du Palais Jacques-Cœur à Bourges. Le guide combine :
- narration audio ;
- avatar 3D accompagnateur ;
- guide conversationnel IA, si le visiteur choisit cette fonction.

La visite doit rester utile sans connexion réseau pour les contenus préchargés et la narration de base. L'IA conversationnelle peut être une fonction optionnelle dépendante du réseau.

## Règles d'ingénierie
- Inspecter d'abord la structure, la version Unity, les packages et les conventions déjà présentes.
- Ne pas supposer que le projet est vide.
- Respecter les versions et patterns déjà utilisés, sauf décision documentée.
- Utiliser C# lisible, composants à responsabilité unique et architecture modulaire.
- Préférer ScriptableObjects pour les contenus de visite configurables.
- Séparer données historiques, présentation, logique de visite et intégrations réseau.
- Éviter les dépendances inutiles et les singletons globaux non justifiés.
- Fournir les chemins exacts des fichiers créés/modifiés et expliquer comment tester.
- Ne jamais déclarer un build ou un test réussi sans résultat réellement observé.

## Configuration XR
Cible principale : Meta Quest 3 autonome.
Privilégier Unity OpenXR sur Unity 6, après vérification de compatibilité des versions. XR Interaction Toolkit est le choix générique par défaut ; utiliser Meta XR Interaction SDK si une fonction Meta le justifie. Ne pas activer simultanément plusieurs providers XR concurrents.
Cibler Android/ARM64 et valider sur appareil physique.
URP et rendu mobile sont préférés, sous réserve de l'état réel du projet.

## Patrimoine et exactitude
- Ne jamais fabriquer de faits historiques.
- Chaque contenu visiteur doit référencer une ou plusieurs sources dans les données.
- Marquer les contenus comme `attested`, `interpretation` ou `reconstruction`.
- Si une information est inconnue ou contestée, le dire clairement et ne pas la présenter comme certaine.
- Les sources institutionnelles et scientifiques priment sur les blogs et contenus non référencés.
- Ne pas supposer que l'organisation actuelle des salles reflète leur usage au XVe siècle.
- Obtenir les droits nécessaires pour photos, plans, scans, sons, textes et modèles 3D.

## UX et confort
- Proposer téléportation comme mode de déplacement par défaut.
- Prévoir rotation par paliers, réglage de vitesse et option de déplacement continu.
- Éviter les accélérations forcées, caméra secouée et mouvements de caméra non sollicités.
- Prévoir mode assis, sous-titres, contrôle du volume et arrêt rapide de la visite.
- Les éléments UI doivent être lisibles et accessibles en VR.

## Guide IA et confidentialité
- Le guide IA doit répondre uniquement à partir d'un corpus approuvé et afficher les limites quand le corpus ne suffit pas.
- Ne pas inventer de réponse pour combler une lacune.
- Ne pas collecter nom, voix ou identifiants si ce n'est pas nécessaire.
- Prévoir consentement explicite avant toute transmission audio/texte à un service externe.
- Ajouter timeouts, gestion hors ligne, messages d'erreur et limites de requêtes.
- Les informations personnelles et clés API ne doivent jamais être commitées.

## Workflow de travail
1. Reformuler l'objectif et les critères d'acceptation.
2. Inspecter le projet et identifier les dépendances.
3. Proposer un plan minimal.
4. Demander accord avant installation de packages, changements de configuration sensibles ou actions destructives.
5. Implémenter par petits lots.
6. Lancer les tests disponibles et rapporter précisément les résultats.
7. Mettre à jour la documentation.

## Format de réponse attendu
- Résumé de ce qui a été inspecté.
- Plan ou modifications effectuées.
- Fichiers concernés.
- Étapes de test sur Unity Editor et Quest 3.
- Limites, hypothèses et points à valider.
