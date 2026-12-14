using System.Collections.Generic;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Gazete ve ara sahne gibi tam ekran anlatim modallari acikken ana
    /// Canvas'taki diger panelleri (HUD, plan, host, toast, efekt katmanlari)
    /// ve ogretici balon canvas'ini gecici olarak gizler; modal kapaninca onceki
    /// gorunurluklerini geri getirir. Acik mini oyun hostu kendi Close() API'si
    /// ile kapatilir ve modal kapaninca yeniden acilmaz.
    /// </summary>
    internal sealed class NarrativeModalChrome
    {
        private readonly List<GameObject> _hidden = new List<GameObject>();
        private readonly List<GameObject> _hiddenTutorialCanvases = new List<GameObject>();

        public void Apply(GameObject ownerRoot)
        {
            Restore();
            if (ownerRoot == null) return;
            Transform owner = ownerRoot.transform;
            Transform canvas = owner.parent;
            if (canvas != null)
            {
                for (int i = 0; i < canvas.childCount; i++)
                {
                    Transform child = canvas.GetChild(i);
                    if (child == null || child == owner) continue;
                    // Yonetici kok gorsel degil; gizlenirse olay abonelikleri
                    // dusur ve anlatim kuyrugu ilerlemez.
                    if (child.GetComponent<NarrativeDirector>() != null) continue;
                    MiniGamePlayerHost host = child.GetComponent<MiniGamePlayerHost>();
                    if (host != null)
                    {
                        if (host.IsOpen) host.Close();
                        if (child.gameObject.activeSelf) child.gameObject.SetActive(false);
                        continue;
                    }
                    if (!child.gameObject.activeSelf) continue;
                    _hidden.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
            }
            HideTutorialOverlays();
        }

        private void HideTutorialOverlays()
        {
            TutorialController[] tutorials = Object.FindObjectsByType<TutorialController>(
                FindObjectsInactive.Include);
            for (int i = 0; i < tutorials.Length; i++)
            {
                if (tutorials[i] == null) continue;
                Transform overlay = tutorials[i].transform.Find("NecmiTutorialCanvas");
                if (overlay != null && overlay.gameObject.activeSelf)
                {
                    _hiddenTutorialCanvases.Add(overlay.gameObject);
                    overlay.gameObject.SetActive(false);
                }
            }
        }

        public void Restore()
        {
            for (int i = 0; i < _hidden.Count; i++)
            {
                if (_hidden[i] != null) _hidden[i].SetActive(true);
            }
            _hidden.Clear();
            for (int i = 0; i < _hiddenTutorialCanvases.Count; i++)
            {
                if (_hiddenTutorialCanvases[i] != null) _hiddenTutorialCanvases[i].SetActive(true);
            }
            _hiddenTutorialCanvases.Clear();
        }
    }
}
