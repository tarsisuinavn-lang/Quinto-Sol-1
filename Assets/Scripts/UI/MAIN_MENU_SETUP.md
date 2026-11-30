# Main Menu - Unity (Quinto Sol)

A basic main menu controller for Unity UI (Canvas) with Play, Options, Back and Quit buttons, plus an optional volume slider.

## Suggested hierarchy
- Canvas (Screen Space - Overlay)
  - Background (Image)
  - MainPanel
    - GameTitle (TextMeshPro)
    - PlayButton
    - OptionsButton
    - QuitButton
  - OptionsPanel (initially inactive)
    - VolumeSlider
    - BackButton
- EventSystem
- MainMenuManager (empty GameObject with MainMenuController)

## Setup
1. Put `MainMenuController.cs` inside `Assets/Scripts/UI/` (create folders if needed).
2. Create a Canvas, set Canvas Scaler to **Scale With Screen Size** (reference resolution 1920 x 1080).
3. Add an EventSystem (Unity usually creates one automatically when adding UI).
4. Create the panels/buttons above. Use TextMeshPro for labels if desired.
5. Add MainMenuController to MainMenuManager and drag the relevant panels/buttons into its Inspector fields.
6. The Options panel can include a UI Slider. Assign it to Volume Slider; it is optional.
7. Create your gameplay scene and add it to **File > Build Profiles (or Build Settings) > Scenes in Build**. Set its exact name in Game Scene Name (default: Game).
8. Ensure the menu scene is also included in the build list and is the first scene.
9. Test Play, Options/Back, volume and Quit.

## Visual direction suggestion
Use a full-screen atmospheric background image, a dark translucent panel, large title text, and buttons with subtle hover/selected states. Keep UI contrast high and readable.

## Notes
- The Play button loads the scene name configured in the Inspector.
- Quit exits the standalone build; in the Editor it also stops Play mode.
- This is a starter script; it does not create UI objects or artwork automatically.
