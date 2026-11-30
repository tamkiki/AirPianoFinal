using UnityEngine;

namespace DesertBloom
{
    public static class BloomData
    {
        public static readonly string[] ScaleNames = { "Jimson Weed / C Lydian", "Red Hills Dusk / F Maj9", "Oriental Poppy / G Mixolydian", "Black Iris Sky / D Dorian", "Song scale / C Major" };
        public static readonly int[][] Intervals = { new[] {0,2,4,6,7,9,11}, new[] {5,7,9,12,14,17,19}, new[] {-5,-3,-1,0,2,4,5}, new[] {2,4,5,7,9,11,12}, new[] {0,2,4,5,7,9,11} };
        public static readonly string[][] Notes = { new[] {"C","D","E","F#","G","A","B"}, new[] {"F","G","A","C","D","F'","G'"}, new[] {"G","A","B","C","D","E","F"}, new[] {"D","E","F","G","A","B","C'"}, new[] {"C","D","E","F","G","A","B"} };
        public static readonly string[] Species = {"Canna", "Poppy", "Jimson", "Calla", "Hibiscus", "Iris", "Glory"};
        public static readonly string[] Shortcuts = {"1 / A", "2 / S", "3 / D", "4 / F", "5 / G", "6 / H", "7 / J"};
        public static readonly int[] Petals = {8,7,6,7,8,6,7};
        public static readonly float[] Aspect = {.64f,.78f,.68f,.62f,.75f,.72f,.74f};
        public static readonly float[] Y = {.50f,.43f,.53f,.41f,.52f,.44f,.50f};
        public static readonly float[] Radius = {54,58,56,57,55,57,54};
        public static readonly string[][] OuterHex = {new[]{"b5121b","ff2e24","ff9429"},new[]{"c9182b","ff3b30","ff8c42"},new[]{"d9e6ff","fff9eb","ffe39e"},new[]{"e07a16","ffaa1d","ffe66d"},new[]{"b8293d","ff4d6d","ff9ebb"},new[]{"24124d","5a2ca0","9d6bff"},new[]{"164278","2575fc","74ebd5"}};
        public static readonly string[][] InnerHex = {new[]{"ff4526","ffb72b","fff08a"},new[]{"ff4d36","ffaa4c","ffe39f"},new[]{"ffffff","fff3c4","ffd369"},new[]{"ffbe2e","ffe875","fffbe0"},new[]{"ff5c77","ffb3c6","ffe5ec"},new[]{"48238c","8e63ce","d8b4fe"},new[]{"3a86ff","80ffdb","e0fbfc"}};
        public static readonly string[] Centers = {"6b0d14","1f1024","4a7c59","ff9500","590d22","f7b801","fff1a8"};
        public static readonly string[] Stamens = {"ffe45e","7b4dff","f5b727","fff3a1","ffd166","fde047","ffd166"};
        public static readonly int[] Ode = {2,2,3,4,4,3,2,1,0,0,1,2,2,1,1,2,2,3,4,4,3,2,1,0,0,1,2,1,0,0};
        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        // One equal-tempered tuning: semitone zero is C4, nine is A4=440 Hz.
        // The legacy boolean remains for existing in-memory playback structures and cannot change tuning.
        public static float Frequency(int semitone, bool unused=false) => 440f * Mathf.Pow(2, (semitone-9) / 12f);
        public static string PitchName(int semitone){int midi=semitone+60;string[] names={"C","C#","D","D#","E","F","F#","G","G#","A","A#","B"};return names[(midi%12+12)%12]+(midi/12-1);}
        public static float KeyX(int note) => 256 + (note + .5f) * (768f / 7);
    }
}
