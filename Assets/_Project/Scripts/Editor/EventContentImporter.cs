using System.Collections.Generic;
using System.IO;
using HouseEdge.Data;
using HouseEdge.Simulation;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Editor
{
    // House Edge/Content/Import Events
    // content/events/*.json -> Assets/_Project/ScriptableObjects/Events/*.asset
    // Parse/mapping cekirdegi EventsJsonImporter (saf), bu sinif yalnizca
    // Unity asset yazimini yapar. Calistirma Unity Editor gerektirir.
    public static class EventContentImporter
    {
        private const string OutputFolder = "Assets/_Project/ScriptableObjects/Events";

        [MenuItem("House Edge/Content/Import Events")]
        public static void ImportEvents()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string eventsFolder = Path.Combine(projectRoot, "content", "events");
            string instantPath = Path.Combine(eventsFolder, EventsJsonImporter.InstantEventsFileName);
            string decisionPath = Path.Combine(eventsFolder, EventsJsonImporter.DecisionEventsFileName);

            if (!File.Exists(instantPath) || !File.Exists(decisionPath))
            {
                Debug.LogError("[EventContentImporter] Olay JSON'lari bulunamadı: " + eventsFolder);
                return;
            }

            string instantJson = File.ReadAllText(instantPath);
            string decisionJson = File.ReadAllText(decisionPath);
            EventsImportResult result = EventsJsonImporter.ParseBoth(instantJson, decisionJson);

            for (int i = 0; i < result.Warnings.Count; i++)
            {
                Debug.LogWarning("[EventContentImporter] " + result.Warnings[i]);
            }
            if (!result.Success)
            {
                for (int i = 0; i < result.Errors.Count; i++)
                {
                    Debug.LogError("[EventContentImporter] " + result.Errors[i]);
                }
                Debug.LogError("[EventContentImporter] Ithal iptal edildi: " + result.Errors.Count + " hata.");
                return;
            }

            if (!Directory.Exists(Path.Combine(projectRoot, OutputFolder)))
            {
                Directory.CreateDirectory(Path.Combine(projectRoot, OutputFolder));
                AssetDatabase.Refresh();
            }

            int created = 0;
            int updated = 0;
            for (int i = 0; i < result.Definitions.Count; i++)
            {
                ExtendedEventDefinitionData definition = result.Definitions[i];
                string assetPath = OutputFolder + "/" + definition.Id + ".asset";
                EventCard card = AssetDatabase.LoadAssetAtPath<EventCard>(assetPath);
                bool isNew = card == null;
                if (isNew)
                {
                    card = ScriptableObject.CreateInstance<EventCard>();
                    AssetDatabase.CreateAsset(card, assetPath);
                    created++;
                }
                else
                {
                    updated++;
                }
                card.ApplyExtData(definition);
                EditorUtility.SetDirty(card);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EventContentImporter] Tamam: " + result.Definitions.Count + " olay (" +
                      created + " yeni, " + updated + " guncellenen) -> " + OutputFolder);
        }
    }
}
