using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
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

        /// <summary>
        /// D-29 oyun ici rota: aktif mekan varsa Venue, yoksa CityMap
        /// (1. basamak mekan secimi). Sokak sahnesine hicbir durumda donulmez.
        /// Saf karar; EditMode testlerinde dogrulanir.
        /// </summary>
        public static string SceneForActiveVenue(GameState state)
        {
            return RelocationCalculator.FindActiveVenue(state) != null
                ? SceneNames.Venue
                : SceneNames.CityMap;
        }

        /// <summary>
        /// Yeni oyun ve kayit yukleme rotasi (MainMenu, SaveSlotsPanel):
        /// durum yoksa MainMenu, kariyer ozeti bekliyorsa CareerSummary,
        /// aksi halde SceneForActiveVenue.
        /// </summary>
        public static string SceneForGame(GameState state)
        {
            if (state == null)
            {
                return SceneNames.MainMenu;
            }

            if (GameEndChecker.ShouldShowCareerSummary(state))
            {
                return SceneNames.CareerSummary;
            }

            return SceneForActiveVenue(state);
        }

        public static void LoadForGame(GameState state)
        {
            Load(SceneForGame(state));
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
