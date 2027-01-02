[← SimpleMMD](../README.md) · [日本語](Guide.ja.md) · [Marycia expressions](Marycia.md)

# SimpleMMD User Guide

## Installation

1. In **VRChat Creator Companion (VCC) → Settings → Packages → Add Repository**, add each URL once. Skip any you already have.
   - Modular Avatar — `https://vpm.nadena.dev/vpm.json`
   - SimpleMMD — `https://ori-tree.github.io/SimpleMMD/index.json`
2. Open **Projects → Manage Project** beside your avatar project. Find **SimpleMMD**, click **+** and accept the required packages.
3. Click **Open Project**. In Unity, open the scene containing your avatar.

<details>
<summary>Install without VCC</summary>

Install the VRChat Avatars SDK, Modular Avatar and NDMF first. Download the `.unitypackage` from [Releases](https://github.com/ori-tree/SimpleMMD/releases/latest). In Unity, choose **Assets → Import Package → Custom Package**, select the file and click **Import**. Use **Assets → SimpleMMD** in steps 1 and 3. Use only one installation method.

</details>

## Quick Start

This example uses Marycia. Avatar not included.

### 1. Open the SimpleMMD folder in Packages

Open **Project → Packages → SimpleMMD**. **Packages** is below **Assets**.

![Assets and Packages](images/packages.png)
![Simple MMD in list view](images/list.png)

### 2. Add Simple MMD to your avatar

Drag **Simple MMD** onto **bn0010_Marycia** in **Hierarchy**. Keep one setup per avatar.

![Simple MMD under bn0010_Marycia](images/hierarchy.png)

To omit the button, disable **Simple MMD Menu**, set its **Tag** to **EditorOnly**, or delete that child.

### 3. Apply the Marycia preset

Select **Simple MMD** in **Hierarchy**. Drag **Marycia** from **Project → Packages → SimpleMMD → Presets** into **Inspector → Preset**.

![Marycia preset](images/preset.png)
![Empty Preset field](images/empty.png)

### 4. Check Write Defaults

If **00 Write Defaults** shows a green check, skip this step. For stock Marycia with **On 0/136**, choose **Copy Scope → All Assigned** and click **Create and Apply WD On Copies**.

This assigns copies from **Assets → SimpleMMD Generated**. For custom animations, [check compatibility first](#write-defaults).

![All Assigned and the copy button](images/wd.png)

### 5. Detect the face mesh

Click **01 Face Setup → Face Mesh → Detect**. Check for **bn0010_Face**.

### 6. Preview expressions and save the scene

Compare **02 FX Layers in MMD** with the image below. Open **03 MMD Expression Editor → びっくり → Preview** to check the expression in **Scene**.

![The びっくり row](images/expressions.png)

Click **Check Setup**. Once you see **Checks passed**, choose **File → Save**.

![Completed Marycia setup](images/setup.png)

Missing a tab? Open **Window → General** and choose **Project**, **Hierarchy**, **Inspector** or **Scene**.

## Write Defaults

**Match Avatar WD on Build** is on by default. If the avatar’s FX controller uses WD On throughout, compatible accessories follow it during the build. Accessories designed for WD Off may stop working. Turn off this option or disable **Simple MMD Avatar Setup** and rebuild to undo the matching.

For manual copies, **Edit → Undo** restores the previous assignments. The copied files remain.

## Presets

- **Reload Preset** replaces local edits with the selected preset. Updating the package leaves local settings unchanged.
- **Save Preset** overwrites an editable preset.
- **Save As** exports your settings to a new preset.

## Advanced

- **Mute** pauses a layer’s effect during MMD and restores its weight to 1 afterward. **Keep** excludes it from muting. Other layers follow Modular Avatar settings.
- **Save Face Mesh Copy** saves a separate face mesh without changing the avatar.
- **Import MMDSetup** imports mappings from one WataOfuton MMDSetup on the avatar. Keep the original face assigned. After checking the result, disable the old setup.

## Troubleshooting

- **Expressions freeze** — Check **MA Merge Animator (FX)** for WD Off accessories and confirm that Modular Avatar’s **MMD World Support** is enabled.
- **Outfits reset** — Remove outfit layers from **Mute** and check for older controllers that disable all FX.
- **Gestures stop outside MMD** — Other standing stations can also trigger detection.
