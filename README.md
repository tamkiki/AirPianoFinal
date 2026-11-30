# AirPianoFinal

A hand-drawn music game made with Unity 2022.3.39f1. Play seven piano regions with your keyboard, mouse, or an Arduino Mega 2560 and ultrasonic sensor. Hand-drawn flowers respond to playing, with drifting clouds behind them.

## Open and play

1. Download this repository using **Code > Download ZIP**, then extract it completely.
2. In Unity Hub, choose **Add > Add project from disk** and select the extracted folder containing **Assets**, **Packages**, and **ProjectSettings**.
3. Open with **Unity 2022.3.39f1** and allow the packages and assets to import.
4. The **HandDrawnGarden** scene opens on first import. Press **Play**. If needed, open `Assets/Scenes/HandDrawnGarden.unity` manually.

The hand-drawn scene is also first in Build Settings, so a built game starts there automatically. This repository contains Unity source; downloading the ZIP alone does not install a standalone game.

## Controls and modes

- Play with **1–7**, **A S D F G H J**, or click the piano keys.
- **Free Mode:** play freely, replay your recording, or choose Song practice.
- **Game Mode:** choose a song and speed, then Start playing. Wait for the countdown and follow the yellow Press cue.
- **Guidance:** listen to the selected song at its reference tempo.
- **Settings:** adjust sound and connect Arduino. **My progress:** review completed attempts.

Green indicates Correct; red indicates an error or Miss. Game scores are out of 100: Perfect receives full credit, Good 60%, and Miss zero. Wrong keys do not deduct points. The challenge ends on its timeline. Recordings, settings and completed results are stored locally.

## Arduino IDE firmware

Open **`Arduino/AirPiano7Notes/AirPiano7Notes.ino`** in Arduino IDE.

1. Install **Arduino AVR Boards**, then select **Arduino Mega or Mega 2560**, processor **ATmega2560**.
2. Connect the HC-SR04: **Trig → D4**, **Echo → D3**, **VCC → 5V**, **GND → GND**.
3. Select the actual USB port and upload. COM3 is the initial Windows preference; the actual port may differ.
4. Close Serial Monitor/Serial Plotter before connecting from the game. In Settings, select the port and Connect.

Serial speed: **9600 baud, 8N1**. The firmware sends `INFO`, `NOTE` and `STATE` lines; heartbeat packets do not play notes.

| Distance | Keyboard region |
| --- | --- |
| 2–10 cm | 1 / A |
| 10–20 cm | 2 / S |
| 20–30 cm | 3 / D |
| 30–40 cm | 4 / F |
| 40–50 cm | 5 / G |
| 50–60 cm | 6 / H |
| 60–70 cm | 7 / J |

Stay near the center of each region. Boundary hysteresis reduces jitter. Hold a region to trigger once; move away and re-enter to repeat the same key. No echo and distances outside the playable range release the key. Measurements below 2 cm are unreliable and are ignored.

Disconnect the game before uploading firmware. On macOS, select the appropriate `/dev/cu.*` USB device. Real sensor accuracy and Mac hardware behavior depend on the connected equipment.

## Build

Install the matching Unity platform build module. Use **File > Build Settings** with **HandDrawnGarden** first, or **AirPiano > Build Windows**. Required local package archives and instrument source/license files are included. Preserve attribution files under Assets and Reference.

For a complete source checkout including large assets, install Git LFS and run:

```sh
git clone https://github.com/tamkiki/AirPianoFinal.git
cd AirPianoFinal
git lfs pull
```

Unity caches, local records, test reports and previous builds are excluded.
