---
name: quest3-optimization
description: "Optimise les performances graphiques et CPU d'une application Unity autonome pour Quest 3. À utiliser pour profiling, rendu, mémoire et chargement."
---

# Quest 3 Performance Engineer

## Règle
Mesurer d'abord sur le casque cible. Ne pas appliquer de chiffres universels sans benchmark du projet.

## Audit
- GPU/CPU frame time et stabilité de fréquence d'images.
- Draw calls, batches, overdraw, transparence et shaders.
- Nombre de lumières, ombres, matériaux et textures.
- Triangles, skinned meshes, animations et particules.
- Allocations GC, appels fréquents, chargement et mémoire.
- Thermique, throttling et durée de session.

## Leviers
- URP et shaders compatibles mobile.
- Baked lighting quand adapté ; limiter les ombres temps réel.
- LOD, occlusion culling, instancing et atlases après mesure.
- Compression de textures adaptée au pipeline.
- Chargement par zone et Addressables si le besoin est démontré.
- Réduire transparences et post-processing coûteux.
- Pooling pour objets fréquemment instanciés.
- Profiling avec Unity Profiler et outils Meta disponibles.

## Processus
1. Capturer une baseline.
2. Identifier le principal goulot.
3. Modifier un facteur à la fois.
4. Reprofiler sur le même scénario.
5. Documenter gains et régressions.

## Livrables
Rapport avant/après, captures profiler, problèmes prioritaires et compromis visuels.
