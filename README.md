# CalmSpace VR

**[Launch the interactive demo](https://manasapriyar.github.io/CalmSpace-VR/)** · No installation, headset or chest strap required.

Explore a rooftop, an enclosed room and a butterfly meadow. The prototype adjusts exposure using self-reported distress and simulated or live heart rate. Each increase requires confirmation.

## Project scope

Research demonstration only. The simulated values and illustrative pacing rules do not diagnose anxiety or establish treatment efficacy. Use simulated inputs for interviews. The public demo is a standalone WebGL/WebXR page. The separate Unity client is for a PC connected to the headset.

## Try it in 30 seconds

Launch the demo above or open index.html in Chrome or Edge. No installation or network is necessary for desktop playback. Choose Heights, press Play demo, drag to look down, select 2 and confirm. Raise distress to 6 for a one-level reduction. At 8 the scene pauses. Lower the slider and resume, then End to review. Try the room or insects after ending. History lives in this tab and exporting JSON writes a local file. Avoid sharing identifiable data.

## Browser VR and direct Bluetooth

On a compatible immersive WebXR browser open the HTTPS page, start playback, then choose Enter VR. Use floor tracking, remain seated and keep a clear space. Trigger pauses and exits, squeeze lowers one level with optional haptics. Desktop uses Esc. WebXR support and Bluetooth availability depend on the device and browser. The in-headset view contains the scene, with controls and suggestions in the browser dashboard. Exit VR for dashboard changes.

To use direct BLE, wear and activate the Polar H10, release competing Bluetooth connections, and choose Polar H10 then Bluetooth. Choose the intended strap in the browser picker. Complete readiness and wait for ten readings. Use the local PC route below when the headset browser lacks BLE. Do not connect both routes to the same strap simultaneously.

## Desktop console and Lab Streaming Layer

Use a trusted, isolated PC/network. LSL may expose unencrypted heart-rate samples on your LAN. The control server binds to loopback. Run only one console tab. Close it and stop Python with Ctrl+C after use. No patient identifiers are needed. Use Python 3.11 or 3.12 with a compatible liblsl runtime.

From the extracted folder in PowerShell run

    python bridge.py --mode demo

Open http://127.0.0.1:8765 and press Play demo for Unity sync. Alternatively choose Polar H10 then Synthetic test and complete readiness for a test feed without dependencies. This mode bypasses LSL.

For the real LSL library with simulated data, stop the previous server and run

    python -m venv .venv
    .\.venv\Scripts\python -m pip install -r requirements.txt
    .\.venv\Scripts\python bridge.py --mode test-lsl

Select Synthetic test as above. The simulator sends one-channel BPM via a pylsl outlet. An inlet resolves this process's unique source ID and reads fresh samples. Confirm calibration completes and the console shows changing values.

For hardware, run

    .\.venv\Scripts\python bridge.py --mode polar

Keep only the target H10 active nearby. The bridge selects the first matching Polar H10. Select Local LSL in the console. The data path is H10 BLE heart rate measurement to Bleak, pylsl outlet and inlet, local /pulse, browser pacing rules, local /state, Unity. No ECG or HRV analysis. The public page cannot directly connect to the desktop LSL server.

## Unity VR Template integration

Use a desktop Unity VR Template project with OpenXR and a working XR Origin, tracked controllers and lighting. Copy CalmSpaceXR.cs into Assets. In a clean scene with a floor-level origin at (0,0,0), remove sample meshes, keep the rig and lights, and attach CalmSpaceXR to an empty object at the origin with unit scale. Keep a Lit shader available in the editor. Run on the same Windows PC as the bridge, with Quest Link or Air Link and the correct active OpenXR runtime. This is a component for an existing template, not a standalone Android APK. Use the Editor for initial testing.

Enter Play mode and start the local browser session. Unity polls the bridge for scene, intensity and builder settings. It generates separate simple geometry for the lookout, room and insects. Audio, daylight controls, ratings and guidance remain browser features. Pull either trigger to hide the stage and send a stop. Check the console pauses. Confirm the stage disappears when browser updates stop. Run these tests without a participant before any hardware demonstration. An inactive stage leaves the template environment visible. Do not run WebXR and Unity on one headset at the same time.

## Pacing and limitations

The paper describes four levels, while the slides illustrate three height stages. This implementation uses four. A rule-based engine suggests an increase after ten steady seconds at distress 0-3. A new rise to 6-7 lowers one level. Distress 8-10 pauses. A pulse 20 bpm above the initial mean for five ticks pauses playback. Live signal loss pauses after five seconds without a fresh reading. These are engineering examples chosen for this prototype. The GAD-7 field accepts a precomputed total only. Optional feedback uses short numeric ratings. There is no trained model, full-body tracker or clinical validation.

## Checks

    node test_demo.cjs
    python -B test_bridge.py

These tests use a mock DOM, synthetic BLE bytes and direct handler calls. They check pacing, review, geometry values, signal loss, stale state and controller stop. They do not certify the actual HTTP transport, Unity compilation, LSL discovery or wearable and headset hardware.
