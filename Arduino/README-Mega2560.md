# Arduino Mega 2560 firmware

Open `AirPiano7Notes/AirPiano7Notes.ino` in Arduino IDE. Select **Arduino Mega or Mega 2560**, processor **ATmega2560**, and the actual USB serial port (**COM3** on this workstation).

## Wiring

| HC-SR04 | Mega 2560 |
| --- | --- |
| VCC | 5V |
| GND | GND |
| TRIG | D4 |
| ECHO | D3 |

## Upload and connect

1. Connect the board with a USB data cable.
2. In Unity, disconnect Arduino. Close any other serial monitor using the port.
3. In Arduino IDE, verify and upload the sketch.
4. For diagnostics, open Serial Monitor at **9600 baud**. Close it before connecting Unity.
5. In Unity, select the port and click **Connect Arduino**. DTR resets the board; allow about two seconds for startup.

Communication is 9600 baud, 8N1. Unity does not automatically claim the port on normal startup.

## Distance mapping

| Distance | Keyboard key | NOTE ID |
| --- | --- | --- |
| 0-10 cm | A | 0 |
| 10-20 cm | S | 1 |
| 20-30 cm | D | 2 |
| 30-40 cm | F | 3 |
| 40-50 cm | G | 4 |
| 50-60 cm | H | 5 |
| 60-70 cm | J | 6 |

Intervals include the lower boundary and exclude the upper boundary. HC-SR04 measurements start at approximately 2 cm, so the A zone is effectively 2-10 cm. A distance of 70 cm or more, or an invalid echo, releases the key.

The firmware uses a three-sample median filter, two confirmations, 0.7 cm boundary hysteresis, and a 60 ms loop delay. Holding a zone does not repeat a note; leave and re-enter to repeat it. Zone IDs select Unity keys; actual pitches depend on the song or free-play scale. Calibrate physical distances and latency with the installed sensor.

## Protocol

Each ASCII line ends with a newline:

```text
INFO,AIRPIANO_MEGA2560,1
NOTE,-1,-1.0
STATE,-1,-1.0
NOTE,0,5.0
STATE,0,5.0
```

Only NOTE transitions trigger notes. INFO identifies the firmware; STATE reports the zone and filtered distance once per second. Repeated distance -1 indicates no valid echo.

## Optional command-line tools

Install Arduino IDE with Arduino AVR Boards, or install Arduino CLI. From this folder:

```powershell
./Mega2560.ps1 -Action Compile
./Mega2560.ps1 -Action Status
./Mega2560.ps1 -Action Upload
./Mega2560.ps1 -Action Monitor
```

Use `-Port` to override COM3 or `-ArduinoCli` to specify the executable. Compile requires no connected board. Upload recompiles first. Board identifier: `arduino:avr:mega:cpu=atmega2560`. Output is generated in `Build/Mega2560` and `Output/Mega2560`; these folders are not tracked.
