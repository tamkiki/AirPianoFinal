using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Threading;
using UnityEngine;

namespace DesertBloom
{
    // Independent from Unity so recorded serial streams can exercise the hardware input path.
    public sealed class BloomProtocol
    {
        readonly StringBuilder line=new StringBuilder();
        bool dropping;
        public void Feed(string fragment, Action<int> accept) {
            foreach(char c in fragment) {
                if(c=='\n') {
                    if(!dropping && Parse(line.ToString(),out int note)) accept(note);
                    line.Clear(); dropping=false;
                } else if(!dropping) { if(line.Length>=128)dropping=true; else line.Append(c); }
            }
        }
        public static bool Parse(string text,out int note) {
            note=-1; var fields=text.Trim().Split(',');
            return fields.Length==3 && fields[0]=="NOTE" && int.TryParse(fields[1],NumberStyles.Integer,CultureInfo.InvariantCulture,out note) && note>=-1 && note<7
                && double.TryParse(fields[2],NumberStyles.Float,CultureInfo.InvariantCulture,out double cm) && !double.IsNaN(cm) && !double.IsInfinity(cm) && (note==-1 ? cm==-1 : cm>=0);
        }
    }
    public sealed class BloomNoteGate
    {
        int previous=-1;
        public void Receive(int note,Action<int> play) { if(note< -1 || note>6 || note==previous)return; previous=note; if(note>=0)play(note); }
    }
    // Compatibility for older scenes. The current app uses ArduinoInput directly.
    public sealed class BloomSerial : ArduinoInput { }
}
