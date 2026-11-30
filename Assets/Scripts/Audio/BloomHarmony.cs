using System;

namespace DesertBloom
{
    // Quiet, lower-register chord changes follow each song's phrases, not every melody note.
    public static class BloomHarmony
    {
        public const float BassGain=.18f,UpperGain=.10f;
        public const float ThirdGain=.22f;
        // Place the defining third in the middle register, where small speakers reproduce it.
        public static int ThirdPitch(int songIndex,int bass){
            int rank=BloomCatalog.MainRank(BloomSongs.All[Math.Max(0,Math.Min(BloomSongs.All.Length-1,songIndex))]);
            int root=(bass%12+12)%12;
            bool minor=rank==4 && (root==11 || root==6) || rank==5 && root==9;
            return (root+(minor?3:4))%12;
        }
        static readonly int[][] Starts={new[]{0,7,10,13,21,23},new[]{0,4,8,12,15,19,23,27,28},new[]{0,7,14,21,28,35,41},new[]{0,6,12,18,24,30,36,42},new[]{0,7,14,21,28,35,42,49,55}};
        static readonly int[][] Roots={new[]{0,4,0,0,4,0},new[]{0,4,0,4,0,4,0,4,0},new[]{0,3,4,4,0,3,0},new[]{0,5,3,4,0,5,3,4},new[]{0,4,5,3,0,4,5,3,0}};
        public static int Root(int song,int step) {
            if(song>=Starts.Length)return 0;
            song=Math.Max(0,Math.Min(4,song));int phrase=0;
            for(int i=1;i<Starts[song].Length && Starts[song][i]<=step;i++)phrase=i;
            return Roots[song][phrase];
        }
        public static bool Attack(int song,int step){if(song>=Starts.Length)return step%8==0;song=Math.Max(0,Math.Min(4,song));return Array.IndexOf(Starts[song],step)>=0;}
        public static int AttackCount(int song)=>song<Starts.Length?Starts[song].Length:(BloomSongs.All[song].Notes.Length+7)/8;
        public static int FreeRoot(int note)=>note==0 || note==2 || note==4?0:note==3 || note==5?3:4;
    }
}
