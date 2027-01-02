[← SimpleMMD](../README.md) · [日本語](Guide.ja.md) · [Marycia expressions](Marycia.md)

# SimpleMMD User Guide

## Installation

### [Add SimpleMMD to VCC](https://ori-tree.github.io/SimpleMMD/docs/install.html)

1. Open the link above. Add **Modular Avatar** first if needed. Click **Add SimpleMMD to VCC** and confirm in VRChat Creator Companion (VCC).
2. In **Projects**, click **Manage Project** beside your avatar project. Click **+** next to **SimpleMMD** and accept the required packages.
3. Click **Open Project** and open your avatar scene.

<details>
<summary>Install without VCC</summary>

Install the VRChat Avatars SDK, Modular Avatar and NDMF first. Download the `.unitypackage` from [Releases](https://github.com/ori-tree/SimpleMMD/releases/latest). In Unity, choose **Assets → Import Package → Custom Package**, select the file and click **Import**. Use **Assets → SimpleMMD** in steps 1 and 3. Use only one installation method.

</details>

## Quick Start

This guide uses the included Marycia preset. Other avatars need their own settings. Avatar not included.

### 1. Open SimpleMMD

In **Project**, open **Packages → SimpleMMD**. Look below **Assets** for **Packages**.

![Assets and Packages](images/packages.png)
![Simple MMD prefab](images/list.png)

### 2. Add the prefab

Drag **Simple MMD** onto your avatar in **Hierarchy** (here, **bn0010_Marycia**). Add it only once.

![Simple MMD under the avatar](images/hierarchy.png)

### 3. Select a preset

Select **Simple MMD** in **Hierarchy**. Drag **Marycia** (or **Marycia 2P** for the 2P model) from **Project → Packages → SimpleMMD → Presets** into **Inspector → Preset**. Look for **Loaded**.

![Marycia preset](images/preset.png)
![Drop the preset here](images/empty.png)

### 4. Check Write Defaults

If **00 Write Defaults** has a green check, continue to step 5.

If you use custom animations, [read the notes](#write-defaults) before copying.

For stock Marycia with a warning, set **Copy Scope → All Assigned** and click **Create and Apply WD On Copies**. Check that the mark turns green.

![Copy Scope and the copy button](images/wd.png)

### 5. Set the face mesh

Open **01 Face Setup**. If **Face Mesh** is empty, click **Detect**. For Marycia, check that it shows **bn0010_Face**.

### 6. Check and save

Optional preview: Open **03 MMD Expression Editor**, search for **びっくり**, expand the row and click **Preview**. Check the eyes in **Scene**.

![Expanded びっくり row with Preview](images/expressions.png)

Click **Check Setup** below the editor. When you see **Checks passed**, choose **File → Save**.

![Completed Marycia setup](images/setup.png)

#### 6.1 Remove the menu button (optional)

To omit **Disable MMD**, disable or delete the **Simple MMD Menu** child in **Hierarchy**, or set its **Tag** to **EditorOnly**. Save the scene before uploading.

### 7. Setup complete!

Upload your avatar as usual. MMD mode activates automatically in supported worlds.

## Troubleshooting

- **Missing a tab?** Open it from **Window → General**.
- **Expressions freeze** — Confirm **Mute WD Off Layers in MMD** is on with at least one **Mute** layer, check **MA Merge Animator (FX)** for excluded WD Off layers, and confirm Modular Avatar’s **MMD World Support** is enabled.
- **Outfits or accessories reset** — Remove outfit layers from **Mute**. If a WD Off layer resets during MMD, add it to **Keep** or turn off **Mute WD Off Layers in MMD**. Also check for older controllers that disable all FX.
- **Gestures stop outside MMD** — Try turning on **Disable MMD**. Other standing stations can also trigger detection.

<a name="write-defaults"></a>

<details>
<summary>Write Defaults</summary>

If your animations require WD Off, skip the copy step and keep your original settings.

**Mute WD Off Layers in MMD** is on by default. With at least one FX layer set to Mute, layers with any WD Off state are muted during MMD and return to their default weights on exit. Accessories may temporarily reset. Keep, the base layer and externally controlled layers are excluded. Write Defaults stay unchanged.

For manual copies, **Edit → Undo** restores the previous assignments. The copied files remain.

</details>

<details>
<summary>Presets</summary>

- **Reload Preset** replaces local edits with the selected preset. Updating the package leaves local settings unchanged.
- **Save Preset** overwrites an editable preset.
- **Save As** exports your settings to a new preset.

</details>

<details>
<summary>Advanced</summary>

- **Mute** pauses a layer’s effect during MMD and restores its weight to 1 afterward. **Keep** excludes it from muting. Other layers follow Modular Avatar settings.
- **Save Face Mesh Copy** saves a separate face mesh without changing the avatar.
- **Import MMDSetup** imports mappings from one WataOfuton MMDSetup on the avatar. Keep the original face assigned. After checking the result, disable the old setup.

</details>
