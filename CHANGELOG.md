# Changelog

## 1.0.7

- Replaced **Match Avatar WD on Build** with **Mute WD Off Layers in MMD** (on by default). Existing saved settings migrate automatically.
- During MMD, eligible FX layers with any WD Off state are muted to Weight 0 and restored to their default weight on exit. Original Write Defaults settings stay unchanged.
- Excludes explicit Keep layers, existing MMD-controlled layers, the base layer, and externally controlled FX layers, logging warnings for layers that cannot be safely restored.
- Accessories on muted layers may temporarily reset during MMD.

## 1.0.6

- Remember open and closed Inspector sections across selections and Unity restarts.

## 1.0.5

- Added a Marycia 2P preset with adjusted eyelids, pupil size and smiles.
- Preview now uses the same mesh generation as the build, including replaced shapes and nonzero starting weights.
- Automatically pause FaceEmo expressions during MMD with the default FaceEmo 1.7.0 setup.

## 1.0.4

- Drag the Simple MMD prefab onto an avatar to add setup and an optional Disable MMD toggle.
- The toggle restores muted FX layers. Leave Simple MMD Menu inactive, mark it EditorOnly or delete it to omit the button and its synced parameter. Existing component-only setups keep their previous behavior.
- Added English and Japanese screenshot guides for a fresh Marycia setup.
- Verified in VRChat on Marycia that Disable MMD can be switched on and off during a dance.

## 1.0.3

- Search for **Simple MMD Avatar Setup** in Add Component. Existing setups keep their settings.
- Revised 18 of the 47 Marycia expressions. Blushing now changes only cheek color. Small pupils use a weight of 150. Surprise, cartoon eyes and mouth shapes have more distinct poses.
- Added a Marycia expression preview sheet to the release. Existing avatar settings stay unchanged until you reload the preset.

## 1.0.2

- New WD On controller copies go to `Assets/SimpleMMD Generated`. Existing copies stay in place.

- Match Avatar WD on Build now defaults to On and only affects the build copy. Existing saved Off values are preserved. Disable matching and rebuild if a WD Off accessory stops working.

- Review MA Merge Animator FX components and enable Match Avatar Write Defaults individually or together with Undo.

- Use ハイライト消 for the highlight target in new mappings, MMDSetup imports and the Marycia preset to match Avatar Optimizer. Existing local settings stay unchanged. Reload the preset only if you want to replace local expressions and FX layer selections.

## 1.0.1

- Choose Auto, English or Japanese for inspector guidance. Button and section names remain in English.
- Read expression mappings in aligned MMD Target, Status and Source columns. Hover over shortened names to see them in full.
- Find Save Face Mesh Copy under Advanced, alongside Import MMDSetup and the installed version.
- Follow the new setup hints and use Reload Preset to restore saved settings. The inspector now reports Write Defaults copy failures.

## 1.0.0

Initial Unity and VPM release. Final in-world verification is pending.

- Configure face detection, FX layers, expression mappings and setup checks in Avatar MMD Setup.
- Store expressions and FX settings in one preset. Includes a preset for stock Marycia.
- Keep existing expressions or combine up to two inputs and preview the result in the Scene view.
- Prepare the face path and generate expressions on the NDMF build copy. Detect non-seated stations alongside Modular Avatar detection.
- Apply Write Defaults changes to controller copies created explicitly by the user.

### Migrating from development builds

Earlier SimpleMMD mapping assets are incompatible. Back up your settings, load a new preset and check the FX layer list. Automatic WD conversion was removed. Create and apply copies manually if needed.
