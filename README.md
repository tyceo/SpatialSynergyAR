# Spatial Synergy AR Prototype

This Prototype compares up to two 3D models in the same AR space. 

## What it does

- Loads up to two GLB models into a shared AR space.
- Lets you move, rotate, and scale each model independently using on-screen controls.
- Lets you show or hide either model and reset its alignment.
- Provides an adjustment-step slider and a display of model dimensions.
- Saves and loads alignment settings locally.

The models start together in front of the camera when you load one. Loading a different file into either model layer replaces the model in that layer.

## Setting it up

1. Open the project in **Unity 6000.5.0b2** and allow Unity to import its packages.
2. Open the AR scene you want to use. Check that it has an AR camera and the AR setup needed for your target device.
3. Add or inspect the controls prefab at `Assets/Thomas/Other/ARControls.prefab`.
4. On Android, build the project for a compatible AR device. Use the file picker in the app to choose up to two GLB files.
5. To try loading models in the Unity Editor, assign model sources in the Inspector instead of using the Android file picker.

Prototype scripts are in `Assets/Thomas/Scripts`. The project is based on the AR Foundation samples repository, so it also contains sample scenes and incomplete features unrelated to this prototype.

## Tools and packages

It uses **AR Foundation** for AR, **glTFast** for loading GLB files, and **Unity UI** and **TextMesh Pro** for the controls. Android file selection uses a bundled **Native File Picker** plugin. The project also includes **ARCore**, **ARKit**, and the **Universal Render Pipeline**.

## Current limitations

- Model alignment is manual; the prototype does not automatically match a model to a scan or place it on a detected surface.
- Saving an alignment saves the adjustments, not the model files or their position in the room. Models need to be loaded again in a new session.
- An opacity component exists, but it still needs to be connected to the main controls and checked with different materials.
- The controls prefab needs its Inspector assignments checked before use. The adjustment-step slider also needs a small fix for an unassigned controller, and large steps can make scaling too aggressive.
- The file picker is implemented for Android; I have not implemented the equivalent iOS workflow.

```
