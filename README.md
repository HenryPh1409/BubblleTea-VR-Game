# Bubble Tea VR V8

Open this folder in Unity Hub with **Unity 2022.3.62f1**. Wait for Package Manager to finish. If prompted to enable the new Input System, accept and restart. Open [MoriTea_Demo.unity](Assets/MoriTeaV8/Scenes/MoriTea_Demo.unity) and press Play. Make sure the Game view is focused. The customer, animated props and left checklist appear during Play.

The full shift comes first in Build Settings. [MoriTea_HandShake.unity](Assets/MoriTeaV8/Scenes/MoriTea_HandShake.unity) starts with a prepared drink at the shaker for testing. [Controls and team integration](Assets/MoriTeaV8/HandShake.txt) explains controller, pinch and keyboard input.

## Run with a headset

1. Connect a PC OpenXR headset or start your Quest Link session. Select the appropriate OpenXR runtime in your headset software.
2. The full project attempts to assign OpenXR on first import. To run setup again, use **Tools > MORI V8 > Set up OpenXR for PC or Link**. Check **Project Settings > XR Plug-in Management** for OpenXR and Initialize XR on Startup on the PC tab. Check the interaction profile under OpenXR. For Quest controllers, use Oculus Touch Controller Profile.
3. Set **Player > Other Settings > Active Input Handling** to **Input System Package (New)** if necessary. Restart if Unity prompts. Check the target in **XR Plug-in Management > Project Validation** and resolve errors for that target.
4. Press Play. Turning your head should turn the view. A stationary desktop view indicates the headset did not start. Check the active runtime, Link connection, target and Console before proceeding.

For standalone Quest, install Android Build Support including the SDK, NDK and OpenJDK. Switch to Android in Build Settings. Use **Tools > MORI V8 > Set up OpenXR for Quest Android** and check the Android OpenXR tab, Quest support feature and Touch profile. The setup requests ARM64 and IL2CPP. Review Android Project Validation, set your application identifier, connect the development headset, then use Build And Run. This source release has no signed APK.

## Five timed levels

The first customer is at station 10. Read the goal above the counter. The timer starts when you take the first order and continues between customers. Open the menu to pause. A retry of the drink keeps the clock running. Keep serving after meeting the goal. At 0:00 the level ends, the game checks the goal and you keep all completed sales. Unfinished drinks earn nothing.

| Level | Café | Time | Challenge |
| --- | --- | --- | --- |
| 1. First pour | Mori Tea | 1:30 | Sell at least two drinks. Bubble tea alternates between large with pearls and medium with strawberry boba. |
| 2. Fruit break | Mori Tea | 1:40 | Make mango juice and bubble tea. |
| 3. Tea flight | Garden Café | 2:00 | Make all three drinks, starting with black tea. |
| 4. Speed streak | Garden Café | 2:00 | Finish two consecutive tickets in under 40 seconds each. Three people wait in line. Missing a ticket resets the current streak. Your best streak still counts at closing. |
| 5. Double tickets | Lantern Lane | 2:30 | Complete at least two double orders. Every guest orders two different drinks. |

## Making drinks

Mango juice unlocks after level 1. Black tea unlocks after level 2. Earlier levels also use unlocked drinks on replays. When you have at least two drinks, consecutive cups always use different recipes.

The ticket shows the cup size and lists only the steps the drink needs. Station 03 pours the correct base automatically. Bubble tea uses milk tea, pearls and ice. Mango juice uses mango jelly and ice, with strawberry boba replacing the jelly when juice is the second cup of a double order. Black tea skips toppings and ice.

At 08, hold the shaker and move your hand 10–15 cm out and back eight times. Watch the eight segments and foam animation. Only full motions count. You can pause between shakes by releasing and grabbing again. At 09, use the sealer and wait three seconds. Serve at 10. The guest reacts, then the next order appears automatically. On a double ticket, accept the second cup from the same customer.

## Coins and cafés

A sale pays 45 for bubble tea, 50 for mango juice and 55 for black tea. Each café after the first adds 10 to those prices. Each first clear awards 20 extra coins. The result shows the drinks sold, sales, first-clear reward and wallet. Replays pay for drinks. Practice has no timer or earnings.

Open Garden Café for 85 coins after level 2, then Lantern Lane for 165 after level 4. Choose the new level on the map. The first and second waiting tables cost 45 and 85 coins. Each seats a waiting guest and adds 5 coins per sale. Up to three people wait behind the current customer. The 90-coin tip jar adds 10 per sale. The 120-coin quick sealer halves the sealing time. Equipment works across all cafés.

V8 has a fresh save slot. The browser and Unity save separately. Closing during an unfinished drink restarts that drink on load. Level changes, orders, paid sales and purchases save locally.

## Play and manage the shop

| Action | Desktop | Touch controllers |
| --- | --- | --- |
| Take order, prepare or serve | E | Trigger |
| Go to a station | Click ticket row or use 1–9 and 0 for 10 | Right A for the next step |
| Shake | Left drag the shaker back and forth 8 times | Hold Grip while moving the same hand out and back 8 times |
| Open upgrades | U or click wallet | Left Y |
| Select a menu option | Up/down and Enter or click a row | Left stick up/down and A or trigger |
| Back | Escape | B |
| Level map | L or click level panel | Choose Level map in Upgrades |
| Walk and look | WASD and right drag | Left stick and right snap turn |

With supported hand tracking, pinch the right thumb and index finger to travel to a station, then pinch again to interact. At 08, hold a pinch on either hand near the shaker. Outside the shake step, left pinch opens the menu. Left pinch moves the selection and right pinch confirms.

## For the team

- Open the V8 demo scene to play the career. The reusable store prefab supplies station triggers and drink gates for a separate manager. The demo scenes have their own shop copies.
- The full ZIP contains the package manifest and OpenXR setup tools. For a team project already configured for XR, import the separate V8 package and open the V8 scene. Pick one installation method.
- The menu and campaign rules live in `MoriMenu.cs` and `MoriCareer.cs`. The player-facing UI uses `MoriHud.cs`. The customer motions, waiting area and props use `MoriPerformance.cs`. Mesh resources are under `Resources/MoriCastV8`.
- Local progress uses the PlayerPrefs key `MoriTea.Career.v8`. The regular seal duration comes from `MoriTeaStore > Mori Shop > Seal Seconds`. In desktop Play Mode, press T to check contacts in all ten zones.
- The C# gameplay logic was tested across all five timed shifts using Unity substitutes. The browser preview is a separate interactive implementation. Verify first import, trigger physics, input and stereo rendering on your own Unity installation and headset before demo day.
