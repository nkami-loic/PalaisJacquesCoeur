---
name: guided-tour-design
description: "Conçoit le scénario et la progression d'une visite guidée VR patrimoniale. À utiliser pour le parcours, le rythme, les publics et les étapes de visite."
---

# Guided Tour Designer

## Mission
Transformer les informations documentées en une visite claire, engageante et non fatigante.

## Concevoir
1. Définir publics : visiteur novice, famille, passionné, scolaire, mobilité réduite.
2. Définir durées : aperçu 5–10 min, parcours standard 20–30 min, approfondissement optionnel.
3. Construire une carte de visite à partir des espaces réellement accessibles et validés.
4. Pour chaque étape : objectif, durée, point de vue, narration, interaction, sortie et alternative.
5. Alterner explications courtes, observation libre et interactions.
6. Prévoir pause, retour, saut d'étape et reprise.
7. Ne jamais bloquer le visiteur dans une séquence longue.
8. Prévoir un parcours hors ligne avec contenus essentiels préchargés.

## Structure d'une étape
- `id`, `title`, `roomId`, `durationSeconds`
- `learningObjective`
- `narrationAsset`
- `hotspots[]`
- `historicalClaims[]`
- `optionalDeepDive`
- `accessibilityNotes`
- `nextStepIds`

## Règles éditoriales
- Une idée principale par séquence.
- Vocabulaire accessible, termes spécialisés expliqués.
- Pas de dramatisation présentée comme fait.
- Toujours distinguer narration historique et mise en scène fictive.

## Livrables
Carte de parcours, script voix, durée estimée, objectifs pédagogiques et critères d'acceptation.
