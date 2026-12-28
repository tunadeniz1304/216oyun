// Tools/make_textures.py tarafindan uretildi; elle degistirme.
using System.Collections.Generic;
using UnityEngine;
namespace Casino
{
    public static class PrintAtlas
    {
        static readonly Dictionary<string, Rect> R = new Dictionary<string, Rect>
        {
            { "roulette", new Rect(0.000488f, 0.750488f, 0.499023f, 0.249023f) },
            { "blackjack", new Rect(0.500488f, 0.750488f, 0.499023f, 0.249023f) },
            { "blackjack65", new Rect(0.293457f, 0.021973f, 0.202148f, 0.100586f) },
            { "reel0", new Rect(0.000488f, 0.625488f, 0.124023f, 0.124023f) },
            { "reel1", new Rect(0.125488f, 0.625488f, 0.124023f, 0.124023f) },
            { "reel2", new Rect(0.250488f, 0.625488f, 0.124023f, 0.124023f) },
            { "reel3", new Rect(0.375488f, 0.625488f, 0.124023f, 0.124023f) },
            { "marquee0", new Rect(0.500488f, 0.687988f, 0.124023f, 0.061523f) },
            { "belly0", new Rect(0.500488f, 0.625488f, 0.124023f, 0.061523f) },
            { "marquee1", new Rect(0.625488f, 0.687988f, 0.124023f, 0.061523f) },
            { "belly1", new Rect(0.625488f, 0.625488f, 0.124023f, 0.061523f) },
            { "marquee2", new Rect(0.750488f, 0.687988f, 0.124023f, 0.061523f) },
            { "belly2", new Rect(0.750488f, 0.625488f, 0.124023f, 0.061523f) },
            { "marquee3", new Rect(0.875488f, 0.687988f, 0.124023f, 0.061523f) },
            { "belly3", new Rect(0.875488f, 0.625488f, 0.124023f, 0.061523f) },
            { "art0", new Rect(0.000488f, 0.500488f, 0.124023f, 0.124023f) },
            { "art1", new Rect(0.125488f, 0.500488f, 0.124023f, 0.124023f) },
            { "art2", new Rect(0.250488f, 0.500488f, 0.124023f, 0.124023f) },
            { "art3", new Rect(0.375488f, 0.500488f, 0.124023f, 0.124023f) },
            { "art4", new Rect(0.500488f, 0.500488f, 0.124023f, 0.124023f) },
            { "art5", new Rect(0.625488f, 0.500488f, 0.124023f, 0.124023f) },
            { "art6", new Rect(0.750488f, 0.500488f, 0.124023f, 0.124023f) },
            { "art7", new Rect(0.875488f, 0.500488f, 0.124023f, 0.124023f) },
            { "neon0", new Rect(0.000488f, 0.375488f, 0.249023f, 0.124023f) },
            { "neon1", new Rect(0.250488f, 0.375488f, 0.249023f, 0.124023f) },
            { "neon2", new Rect(0.500488f, 0.375488f, 0.249023f, 0.124023f) },
            { "neon3", new Rect(0.750488f, 0.375488f, 0.249023f, 0.124023f) },
            { "neon4", new Rect(0.000488f, 0.250488f, 0.249023f, 0.124023f) },
            { "neon5", new Rect(0.250488f, 0.250488f, 0.249023f, 0.124023f) },
            { "clock", new Rect(0.500488f, 0.250488f, 0.124023f, 0.124023f) },
            { "tv", new Rect(0.625488f, 0.250488f, 0.249023f, 0.124023f) },
            { "card0", new Rect(0.875488f, 0.328613f, 0.030273f, 0.045898f) },
            { "card1", new Rect(0.906738f, 0.328613f, 0.030273f, 0.045898f) },
            { "card2", new Rect(0.937988f, 0.328613f, 0.030273f, 0.045898f) },
            { "card3", new Rect(0.969238f, 0.328613f, 0.030273f, 0.045898f) },
            { "cardback", new Rect(0.875488f, 0.281738f, 0.030273f, 0.045898f) },
            { "spot", new Rect(0.906738f, 0.266113f, 0.061523f, 0.061523f) },
            { "keys", new Rect(0.000488f, 0.219238f, 0.249023f, 0.030273f) },
            { "cashier", new Rect(0.250488f, 0.187988f, 0.249023f, 0.061523f) },
            { "fortune", new Rect(0.500488f, 0.000488f, 0.249023f, 0.249023f) },
            { "hilo", new Rect(0.750488f, 0.125488f, 0.249023f, 0.124023f) },
            { "poker", new Rect(0.498535f, 0.001465f, 0.249023f, 0.121094f) },
            { "barbut", new Rect(0.750488f, 0.000488f, 0.249023f, 0.124023f) },
            { "bets", new Rect(0.000488f, 0.125488f, 0.249023f, 0.061523f) },
            { "cay", new Rect(0.250488f, 0.125488f, 0.249023f, 0.061523f) },
            { "poster0", new Rect(0.000488f, 0.000488f, 0.092773f, 0.124023f) },
            { "poster1", new Rect(0.098145f, 0.000488f, 0.092773f, 0.124023f) },
            { "poster2", new Rect(0.195801f, 0.000488f, 0.092773f, 0.124023f) },
        };
        public static Rect Get(string key) => R[key];
    }
}
