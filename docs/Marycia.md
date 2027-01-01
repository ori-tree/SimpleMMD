[← SimpleMMD](../README.md)

# Marycia preset

[Setup](#setup) · [Write Defaults](#write-defaults) · [Credits](#credits)

## Expression preview

Tile **00** shows the neutral face. Tiles **01–47** show each MMD expression at full strength on stock Marycia with the SimpleMMD 1.0.3 preset. A dance can combine several expressions at different strengths.

[Open the full-size comparison](https://github.com/ori-tree/SimpleMMD/releases/download/v1.0.3/Marycia.png)

![Marycia with a neutral face and 47 individually labeled MMD expressions](https://github.com/ori-tree/SimpleMMD/releases/download/v1.0.3/Marycia.png)

## Credits

[Marycia](https://booth.pm/ja/items/6305948) ©BeroarN. The preview illustrates the preset and is excluded from the SimpleMMD MIT license. The avatar is sold separately.

## Setup

**Updating an existing setup?** Use **Save As** to back up custom settings first. Select **Marycia** and use **Reload Preset** to apply the new expressions and FX layer selections.

Start with a copy of your avatar. Enable **MMD World Support** in Modular Avatar. Create an empty GameObject directly under the avatar root and add **Simple MMD → Simple MMD Avatar Setup**. You can also attach the component to the root itself. Keep only one setup active.

Choose **Marycia** in **Preset**. The preset targets the stock avatar. Customized avatars may use different mesh and FX layer names.

| Step | What to do |
| --- | --- |
| 00 Write Defaults | Check assigned controllers and MA Merge Animator (FX). If the stock avatar needs conversion, select **All Assigned** and click **Create and Apply WD On Copies**. |
| 01 Face Setup | Confirm that **Face Mesh** points to the face renderer. If empty, click **Detect** or assign it manually. |
| 02 FX Layers in MMD | Set `FaceSetGesture` and `Lipsync On` to **Mute** and `Face_Ahoge` to **Keep**. Leave outfit layers unlisted. |
| 03 MMD Expression Editor | Enable **Generate Expressions** and check the 47 entries. Use **Issues** to find missing inputs and **Preview** to inspect expressions in the Scene view. |
| Check Setup | Resolve errors, then test gestures before a dance, expressions and outfit changes during the dance, and gesture recovery after exit. |

## Write Defaults

**Check MA Merge Animator (FX)** even when assigned controllers are all On. Accessories with WD Off can freeze MMD expressions. Review the listed layers, then use **Match Avatar WD** or **Match All** to enable MA matching on scene instances. Undo restores the flags. Check accessory behavior after the change. Inactive objects are included. EditorOnly branches are skipped. This pre-build check requires a uniform WD On baseline for matching and cannot predict changes from other build plugins.

**Match Avatar WD on Build** is on by default. Previously saved Off values are preserved. When enabled, Modular Avatar matches eligible appended FX controllers on the build copy when the avatar FX is uniformly WD On. The Inspector marks eligible components with **Will match on build**. Scene components, prefabs and source controllers stay unchanged.

**Animators designed for WD Off may stop working when matching is enabled.** Turn off **Match Avatar WD on Build** or disable the **Simple MMD Avatar Setup** component and rebuild to restore the original MA behavior. Disabling the component also disables SimpleMMD expression and layer setup. Manual **Match Avatar WD**, **Match All** and WD copy changes persist independently and must be undone separately.

**Creating WD copies changes controller assignments in the scene.** SimpleMMD copies saved controllers to `Assets/SimpleMMD Generated`, assigns the copies and resets **Copy Scope** to **Preserve**. By default, it respects WD tags and skips Direct Blend Trees. Undo restores the assignments but leaves the files in place. The build option does not change these assignments.
