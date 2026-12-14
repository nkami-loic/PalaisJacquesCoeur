---
name: conversational-ai-guide
description: "Conçoit un guide conversationnel IA fondé sur un corpus patrimonial approuvé. À utiliser pour questions-réponses, RAG, voix et fonctionnement hors ligne."
---

# Conversational AI Guide

## Mission
Permettre au visiteur de poser des questions sur le palais sans générer de faits non vérifiés.

## Architecture recommandée
- Unity client : interface, capture déclenchée par l'utilisateur, lecture de réponse.
- Backend sécurisé : authentification applicative, orchestration, recherche dans corpus, appels modèle.
- Corpus : fiches historiques approuvées, sources et métadonnées.
- RAG : récupérer les passages pertinents puis générer une réponse strictement fondée sur ces passages.
- Ne jamais intégrer une clé API secrète dans l'application Unity.

## Comportement
1. Répondre dans la langue choisie.
2. Utiliser un langage simple et concis.
3. Fournir les références ou intitulés des sources consultables.
4. Si le corpus ne répond pas, dire : « Je ne dispose pas d'une source fiable pour répondre à cette question. »
5. Distinguer faits et hypothèses.
6. Ne pas inventer de citations, dates, anecdotes ou descriptions de salles.
7. Ne pas donner de conseils médicaux, juridiques ou autres hors périmètre de visite.
8. Limiter longueur, fréquence et coût des requêtes.

## Voix et confidentialité
- Micro activé uniquement après action explicite.
- Afficher clairement quand l'audio est envoyé à un service externe.
- Prévoir saisie texte, désactivation micro et mode sans IA.
- Ne pas conserver les enregistrements par défaut.
- Prévoir consentement, politique de confidentialité et minimisation des données.
- Gérer réseau absent, timeout, erreur fournisseur et réponse vide.
- La visite de base doit fonctionner sans IA distante.

## Tests
Questions factuelles, ambiguës, hors sujet, adversariales, sans réponse dans le corpus, en français et anglais. Mesurer exactitude, taux d'abstention et latence.

## Livrables
Contrat API, schéma de réponse avec sources, prompt système, politique de refus et tests.
