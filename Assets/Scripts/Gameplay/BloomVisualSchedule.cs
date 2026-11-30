using System.Collections.Generic;
namespace DesertBloom {
    // Preserve serialized scene values; retired presentation used value 1.
    public enum BloomTheme { Flowers=0, Dino=2, Garden3D=3, HandDrawn=4 }
    public readonly struct BloomVisualNote {
        public readonly int Key,Pitch,Step;
        public readonly double Due;
        public readonly bool Reward;
        public BloomVisualNote(int key,int pitch,int step,double due,bool reward){Key=key;Pitch=pitch;Step=step;Due=due;Reward=reward;}
    }
    public sealed partial class BloomApp {
        // A copy for renderers only. Never removes, queues or reschedules an audio event.
        public void CopyVisualSchedule(List<BloomVisualNote> output){
            output.Clear();
            foreach(var note in pending)if(note.Source==NoteSource.Demo || note.Source==NoteSource.Take)
                output.Add(new BloomVisualNote(note.Note,note.Settings.MelodyPitch,note.GuideIndex,note.Due,note.Settings.RewardFlower));
        }
    }
}
