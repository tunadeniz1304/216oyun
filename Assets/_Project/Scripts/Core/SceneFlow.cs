using System;
using HouseEdge.Core.Contracts;
using UnityEngine.SceneManagement;

namespace HouseEdge.Core
{
    // Sahne sabitleri ve yükleme (§4.4). Sabitler Contracts'taki
    // SceneNames'ten alınır; yeni sabit orada tanımlanır.
    // Async yükleme veya fade WP1'in iç kararıdır; senkron LoadScene
    // Dalga 1 için yeterlidir.
    public static class SceneFlow
    {
        public static void LoadMainMenu()
        {
            Load(SceneNames.MainMenu);
        }

        public static void LoadStreet()
        {
            Load(SceneNames.Street);
        }

        public static void LoadCityMap()
        {
            Load(SceneNames.CityMap);
        }

        public static void LoadVenue()
        {
            Load(SceneNames.Venue);
        }

        public static void LoadCareerSummary()
        {
            Load(SceneNames.CareerSummary);
        }

        public static void Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                throw new ArgumentException("Scene name must not be empty.", "sceneName");
            }

            SceneManager.LoadScene(sceneName);
        }

        public static UnityEngine.AsyncOperation LoadAsync(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                throw new ArgumentException("Scene name must not be empty.", "sceneName");
            }

            return SceneManager.LoadSceneAsync(sceneName);
        }
    }
}
