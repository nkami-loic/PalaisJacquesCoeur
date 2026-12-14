---
name: quest3-xr-setup
description: "Configure Unity 6 pour Meta Quest 3 autonome avec OpenXR et Android. À utiliser pour audit ou mise en place du projet XR et des réglages de build."
---

# Quest 3 XR Setup

## Objectif
Préparer une application VR autonome pour Meta Quest 3.

## Audit obligatoire
Relever avant modification : version Unity exacte, modules Android installés, XR Plug-in Management, provider XR, OpenXR features, render pipeline, Graphics APIs, scripting backend, architectures CPU, scènes et packages.

## Choix techniques
- Pour Unity 6, privilégier Unity OpenXR selon les recommandations Meta actuelles.
- Ne pas choisir Oculus XR Plugin pour un nouveau projet sans raison de compatibilité documentée : vérifier son statut actuel avant usage.
- Choisir un seul provider XR actif pour Android.
- XR Interaction Toolkit par défaut pour interactions portables ; Meta XR Interaction SDK pour besoins spécifiques Meta.
- Vérifier les profils de contrôleurs Quest et les fonctionnalités OpenXR réellement nécessaires.
- URP recommandé pour une cible mobile autonome, sous réserve du projet existant.

## Procédure
1. Auditer sans modifier.
2. Présenter les versions de packages compatibles et les sources officielles consultées.
3. Demander confirmation avant installation ou modification de Project Settings.
4. Vérifier Android Build Support, SDK/NDK et OpenJDK via Unity Hub.
5. Configurer Android/ARM64, IL2CPP et paramètres graphiques adaptés après validation.
6. Ajouter scène XR Origin, caméra, contrôleurs et/ou mains selon les packages retenus.
7. Vérifier permissions, manifest, orientation et paramètres de signature.
8. Build Development APK, installer via Meta Quest Developer Hub ou ADB après accord.
9. Tester démarrage, tracking, input, suspension/reprise, perte de focus et retour au menu.

## Ne pas faire
- Ne pas inventer des versions de packages.
- Ne pas mélanger OpenXR et un provider concurrent.
- Ne pas désactiver les validations de projet pour masquer une erreur.
- Ne pas publier ni signer une release sans validation.

## Livrables
Checklist, packages exacts et versions vérifiées, réglages modifiés, procédure de build et tests Quest 3.
