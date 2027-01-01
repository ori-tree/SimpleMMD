[← SimpleMMD](../README.md) · [Marycia expression chart](Marycia.md)

# SimpleMMD User Guide

[Quick Start](#quick-start) · [Installation](#installation) · [Presets](#presets) · [Advanced](#advanced) · [Troubleshooting](#troubleshooting)

## Quick Start

[Install SimpleMMD](#installation) first. Screenshots show Marycia with a watch. Your settings may differ. Choose **Auto**, **English** or **日本語** at the top of the Inspector.

### 1. Add the component

In the Hierarchy, right-click the avatar root and choose **Create Empty**. Name the child `Simple MMD`. It should sit beside the face mesh, as shown here.

![Simple MMD directly under bn0010_Marycia beside bn0010_Face](images/hierarchy.png)

Select the new child. In the Inspector, click **Add Component**, search for `Simple MMD` and choose **Simple MMD Avatar Setup**. Keep one active setup. Modular Avatar enables **MMD World Support** by default. If your avatar has MA VRChat Settings, check that the option is enabled.

### 2. Choose a preset

Click the circle on the right of **Preset** and select **Marycia**. Look for **Loaded**, **47 Expressions** and **3 FX Layers**. The example shows the sections collapsed so you can see the whole setup.

![Loaded Marycia preset and the four setup sections](images/setup.png)

For another avatar, leave the preset empty and configure sections 01–03 manually. If you are updating a previous installation, read [Presets](#presets) before reloading.

### 3. Check 00 Write Defaults

If all assigned states are On, skip creating copies. In this example, **On build (1)** means the watch will be matched on the build copy. You do not need to change the watch manually.

![All assigned states On and Marycia Watch marked Will match on build](images/wd.png)

If the assigned controllers need conversion, see [Write Defaults](#write-defaults) before changing them.

### 4. Confirm 01 Face Setup and 02 FX Layers in MMD

Check that **Face Mesh** contains facial blend shapes. If the field is empty or incorrect, click **Detect** or drag the face renderer into it.

![Marycia face renderer, two muted layers and one kept layer](images/face-fx.png)

For stock Marycia, mute **FaceSetGesture** and **Lipsync On** and keep **Face_Ahoge**. Leave outfit layers unlisted. For custom controllers, use **+** to select layers that compete with MMD facial animation.

### 5. Preview and check

Open **03 MMD Expression Editor** and enable **Generate Expressions**. Click **Issues** to find missing inputs. Expand a row such as **びっくり** and click **Preview**. Look for widened eyes in the Scene view, then click **Stop Preview**.

![47 expression targets with Existing, Add and Replace rows and zero issues](images/expressions.png)

Click **Check Setup** at the bottom. Look for **Checks passed** as shown in step 2. Resolve any errors before building. In VRChat, check gestures before the dance, facial movement and outfit changes during it, and gesture recovery after exit.

## Installation

Use [VCC installation](../README.md#installation) for a VRChat avatar project. SimpleMMD requires the Avatars SDK, Modular Avatar and NDMF.

Tested with Unity 2022.3.22f1, VRChat Avatars SDK 3.10.6, Modular Avatar 1.20.2 and NDMF 1.15.4.

### Manual installation

Install Modular Avatar and NDMF first. Choose one of these methods.

- **Unity package** — Download the `.unitypackage` from the [latest release](https://github.com/ori-tree/SimpleMMD/releases/latest) and import all files.
- **Source** — Copy `Assets/SimpleMMD` and `Assets/SimpleMMD.meta` into your project's `Assets` folder. Preserve all nested `.meta` files.

Use only one installation method at a time. Before switching methods, back up the project, move custom presets outside `Assets/SimpleMMD` and remove the old installation.

## Write Defaults

If expressions freeze, check **MA Merge Animator (FX)** for WD Off accessories, even when all assigned controllers are On.

**Match Avatar WD on Build** is enabled by default for new setups. When the avatar FX controller is uniformly WD On, eligible MA Merge Animator FX controllers follow it on the build copy. Accessories designed for WD Off may stop working. To revert, turn off this option or disable Simple MMD Avatar Setup and rebuild.

**Create and Apply WD On Copies** changes scene assignments. If conversion is needed, select **All Assigned**. Undo restores assignments but leaves generated files. Use Undo separately for manual **Match Avatar WD** or **Match All** changes.

## Expressions and FX layers

- **Mute** sets a layer's weight to 0 during MMD and 1 on exit. Check layers with dynamic weights carefully. **Keep** excludes a layer from MMD muting. Unlisted layers follow Modular Avatar settings.
- **MMD Target**, **Status** and **Source** show the expression name, how it will be handled and the input blend shapes. Hover over a shortened name to see it in full. Click anywhere on the row to edit it.
- Enable **Replace Existing** to overwrite an existing expression. Click **+** beside **Source** to combine two inputs. Generation requires a readable mesh and single-frame inputs with positive frame weights.
- **Preview** temporarily changes the face in the Scene view. Click **Stop Preview** to finish. Stop any other animation preview first.

## Presets

Selecting a preset copies expressions and FX settings to the avatar. Face and WD controller assignments stay intact.

- **Reload Preset** replaces local edits with the selected preset’s values. Package updates leave existing avatar settings unchanged.
- **Save Preset** overwrites the selected preset. Other avatars keep their local settings.
- **Save As** exports the current settings to a new preset. This is optional.

## Advanced

- **Save Face Mesh Copy** saves a separate mesh asset with the mapped expressions. It leaves the original mesh and renderer assignment intact. This step is optional because SimpleMMD generates expressions on the build copy.
- **Import MMDSetup** creates a preset from WataOfuton MMDSetup mappings and the current FX settings. Keep the original face assigned and exactly one legacy MMDSetup on the avatar. The 2025.02.11 format requires the original blend shape order. The 2026.02.26 format prefers saved names.

After checking the imported preset, disable the legacy MMDSetup and any separate controller that switches off the entire FX layer. Keep Modular Avatar's **MMD World Support** enabled.

## Troubleshooting

- **Outfits reset during a dance.** Check for older controllers that disable all FX and remove outfit layers from **Mute**.
- **Expressions do not move.** Check that the build copy has a direct child named `Body` with the target blend shapes. SimpleMMD renames an existing conflicting object to a name such as `Body_Original` on the build copy. Animations that control a face parent's position or active state can prevent relocation.
- **Gestures stop in other stations.** When the Mute list has entries, SimpleMMD uses `InStation && !Seated` alongside Modular Avatar detection. Other non-seated stations may also trigger MMD mode.

## Test coverage

Play Mode testing covered 47 individual Marycia expressions and repeated MMD entry and exit. Other avatars, accessories and worlds may behave differently.
