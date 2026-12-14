# Schéma éditorial de contenu patrimonial

Les données de visite doivent être séparées du code et validées par une personne responsable du contenu.

## Exemple JSON de hotspot

```json
{
  "id": "hotspot-exemple-001",
  "title": "Titre court validé",
  "roomId": "room-id-confirmed",
  "summary": "Résumé grand public relu et validé.",
  "narrationAudioKey": "audio.fr.hotspot-exemple-001",
  "status": "attested",
  "confidence": "high",
  "claims": [
    {
      "claim": "Affirmation historique précise.",
      "sourceIds": ["source-cmn-001"],
      "sourceLocation": "Titre de section ou page",
      "reviewStatus": "approved"
    }
  ],
  "languages": ["fr", "en"],
  "estimatedDurationSeconds": 45
}
```

## Valeurs contrôlées
- `status` : `attested`, `interpretation`, `reconstruction`
- `confidence` : `high`, `medium`, `low`
- `reviewStatus` : `draft`, `reviewed`, `approved`

Ne pas afficher au public une fiche contenant une affirmation non approuvée. Pour une reconstitution, expliquer visuellement ou textuellement qu'il s'agit d'une proposition interprétative.
