---
name: palace-environment-3d
description: "Planifie et intègre les environnements 3D patrimoniaux dans Unity. À utiliser pour les salles, plans, scans, modèles Blender, matériaux et éclairage."
---

# Palace Environment 3D

## Objectif
Créer une représentation 3D crédible, performante et documentée du Palais Jacques-Cœur.

## Pipeline
1. Inventorier les sources disponibles : relevés, plans, photogrammétrie, scans, photos et modèles.
2. Vérifier provenance, précision, date, droits et zones manquantes.
3. Définir unités (mètres), origine, orientation, échelle et conventions de nommage.
4. Séparer géométrie attestée, éléments hypothétiques et ajouts de mise en scène.
5. Préparer modèles dans Blender ou outil source ; éviter les modifications destructives des originaux.
6. Créer matériaux PBR sobres ; limiter matériaux uniques et transparences.
7. Utiliser LOD, occlusion culling, lightmaps et textures adaptées au mobile selon mesures.
8. Organiser par salles/zones pour chargement progressif.
9. Ajouter colliders simples, navigation et zones interdites.
10. Vérifier échelle humaine, largeur des passages, escaliers et lisibilité.

## Authenticité
Ne pas reconstruire une salle d'époque sans sources. Toute restitution conjecturale doit être étiquetée comme interprétation, et son niveau d'incertitude doit être documenté.

## Livrables
Inventaire des assets, convention de nommage, scène prototype, liste des inconnues et budget de performance.
