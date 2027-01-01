# SimpleMMD

Let VRChat MMD worlds animate your avatar’s face while you keep control of outfits and accessories. SimpleMMD uses Modular Avatar and NDMF to prepare facial expressions and mute selected FX layers during a dance.

**1.0.3** · [Download](https://github.com/ori-tree/SimpleMMD/releases/tag/v1.0.3) · [Changelog](CHANGELOG.md) · [MIT License](LICENSE)

## Installation

Tested with Unity 2022.3.22f1, VRChat Avatars SDK 3.10.6, Modular Avatar 1.20.2 and NDMF 1.15.4.

### VRChat Creator Companion (VCC)

1. In **Settings → Packages → Add Repository**, add the [Modular Avatar repository](https://vpm.nadena.dev/vpm.json) if you haven't already.
2. Add the SimpleMMD repository using this URL.

   ```text
   https://ori-tree.github.io/SimpleMMD/index.json
   ```

3. Open **Manage Project** for your avatar project and install or update **SimpleMMD**.

### Manual installation

Install Modular Avatar and NDMF first. Choose one of these methods.

- **Unity package** — Download [SimpleMMD-1.0.3.unitypackage](https://github.com/ori-tree/SimpleMMD/releases/download/v1.0.3/SimpleMMD-1.0.3.unitypackage) and import all files.
- **Source** — Copy `Assets/SimpleMMD` and `Assets/SimpleMMD.meta` into your project's `Assets` folder. Preserve all nested `.meta` files.

Use only one installation method at a time. Before switching methods, back up the project, move custom presets outside `Assets/SimpleMMD` and remove the old installation.

## Quick start with Marycia

**Updating an existing setup?** Use **Save As** to back up custom settings first. Select **Marycia** and use **Reload Preset** to apply the new expressions and FX layer selections.

Start with a copy of your avatar. Enable **MMD World Support** in Modular Avatar. Create an empty GameObject directly under the avatar root and add **Simple MMD → Avatar MMD Setup**. You can also attach the component to the root itself. Keep only one setup active.

Choose **Marycia** in **Preset**. [Preview all 47 Marycia expressions](https://github.com/ori-tree/SimpleMMD/releases/download/v1.0.3/Marycia.png). The preset targets the stock avatar. Customized avatars may use different mesh and FX layer names.

| Step | What to do |
| --- | --- |
| 00 Write Defaults | Check assigned controllers and MA Merge Animator (FX). If the stock avatar needs conversion, select **All Assigned** and click **Create and Apply WD On Copies**. |
| 01 Face Setup | Confirm that **Face Mesh** points to the face renderer. If empty, click **Detect** or assign it manually. |
| 02 FX Layers in MMD | Set `FaceSetGesture` and `Lipsync On` to **Mute** and `Face_Ahoge` to **Keep**. Leave outfit layers unlisted. |
| 03 MMD Expression Editor | Enable **Generate Expressions** and check the 47 entries. Use **Issues** to find missing inputs and **Preview** to inspect expressions in the Scene view. |
| Check Setup | Resolve errors, then test gestures before a dance, expressions and outfit changes during the dance, and gesture recovery after exit. |

**Check MA Merge Animator (FX)** even when assigned controllers are all On. Accessories with WD Off can freeze MMD expressions. Review the listed layers, then use **Match Avatar WD** or **Match All** to enable MA matching on scene instances. Undo restores the flags. Check accessory behavior after the change. Inactive objects are included. EditorOnly branches are skipped. This pre-build check requires a uniform WD On baseline for matching and cannot predict changes from other build plugins.

**Match Avatar WD on Build** is on by default. Previously saved Off values are preserved. When enabled, Modular Avatar matches eligible appended FX controllers on the build copy when the avatar FX is uniformly WD On. The Inspector marks eligible components with **Will match on build**. Scene components, prefabs and source controllers stay unchanged.

**Animators designed for WD Off may stop working when matching is enabled.** Turn off **Match Avatar WD on Build** or disable the **Avatar MMD Setup** component and rebuild to restore the original MA behavior. Disabling the component also disables SimpleMMD expression and layer setup. Manual **Match Avatar WD**, **Match All** and WD copy changes persist independently and must be undone separately.

**Creating WD copies changes controller assignments in the scene.** SimpleMMD copies saved controllers to `Assets/SimpleMMD Generated`, assigns the copies and resets **Copy Scope** to **Preserve**. By default, it respects WD tags and skips Direct Blend Trees. Undo restores the assignments but leaves the files in place. The build option does not change these assignments.

## Language

Choose **Auto**, **English** or **日本語** at the top of either inspector. Auto uses Japanese when the Unity Editor is set to Japanese and English otherwise. The setup and preset inspectors share this preference through EditorPrefs. Buttons and section names stay in English to match this guide.

## Expressions and FX layers

- **Mute** sets a layer's weight to 0 during MMD and 1 on exit. Check layers with dynamic weights carefully. **Keep** excludes a layer from MMD muting. Unlisted layers follow Modular Avatar settings.
- **MMD Target**, **Status** and **Source** show the expression name, how it will be handled and the input blend shapes. Hover over a shortened name to see it in full. Click anywhere on the row to edit it.
- Enable **Replace Existing** to overwrite an existing expression. Click **+** beside **Source** to combine two inputs. Generation requires a readable mesh and single-frame inputs with positive frame weights.
- **Preview** temporarily changes the face in the Scene view. Click **Stop Preview** to finish. Stop any other animation preview first.

## Presets

Selecting a preset copies expressions and FX settings to the avatar. Face and WD controller assignments stay intact. **Modified** indicates local changes. **Reload Preset** restores the preset's values. **Save Preset** overwrites the selected preset while other avatars retain their local settings. Use **Save As** to customize a bundled preset.

## Advanced

- **Save Face Mesh Copy** saves a separate mesh asset with the mapped expressions. It leaves the original mesh and renderer assignment intact. This step is optional because SimpleMMD generates expressions on the build copy.
- **Import MMDSetup** creates a preset from WataOfuton MMDSetup mappings and the current FX settings. Keep the original face assigned and exactly one legacy MMDSetup on the avatar. The 2025.02.11 format requires the original blend shape order. The 2026.02.26 format prefers saved names.

After checking the imported preset, disable the legacy MMDSetup and any separate controller that switches off the entire FX layer on your avatar copy. Keep Modular Avatar's **MMD World Support** enabled.

## Troubleshooting

- **Outfits reset during a dance.** Check for older controllers that disable all FX and remove outfit layers from **Mute**.
- **Expressions do not move.** Check that the build copy has a direct child named `Body` with the target blend shapes. SimpleMMD renames an existing conflicting object to a name such as `Body_Original` on the build copy. Animations that control a face parent's position or active state can prevent relocation.
- **Gestures stop in other stations.** When the Mute list has entries, SimpleMMD uses `InStation && !Seated` alongside Modular Avatar detection. Other non-seated stations may also trigger MMD mode.

Unity Play Mode tests covered all 47 individual expressions and repeated entry and exit on stock Marycia. In-world facial animation, exit behavior and compatibility with other avatars still need separate verification.

## License

Original SimpleMMD code and settings by [ori-tree](https://github.com/ori-tree) are available under the [MIT License](LICENSE). The Marycia preset contains expression names, blend values and FX layer names. Avatar models, controllers and external tools are not included.

## Acknowledgments

- [Modular Avatar](https://github.com/bdunderscore/modular-avatar) provides MMD World Support and FX layer merging.
- [NDMF](https://github.com/bdunderscore/ndmf) provides the build pipeline and Animator API used to modify the build copy.
- [WataOfuton MMDSetup](https://booth.pm/ja/items/5527563) informed the expression target list and mapping import logic. The original tool is available under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
- [VRLabs Avatars 3.0 Manager](https://github.com/VRLabs/Avatars-3.0-Manager) inspired the independently implemented Write Defaults copy workflow.
