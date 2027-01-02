using UnityEditor;
using UnityEngine;

namespace OriTree.SimpleMMD
{
    // Keep control names identical across languages so guides match the UI.
    internal static class UiText
    {
        static readonly System.Reflection.PropertyInfo EditorLanguage =
            typeof(Editor).Assembly.GetType("UnityEditor.LocalizationDatabase")?.GetProperty("currentEditorLanguage");

        const string Preference = "io.github.ori-tree.simple-mmd.language";
        static readonly string[] Options = { "Auto", "English", "日本語" };
        static int choice = Mathf.Clamp(EditorPrefs.GetInt(Preference, 0), 0, Options.Length - 1);

        internal static bool Japanese => choice == 2 || (choice == 0 &&
            EditorLanguage?.GetValue(null) is SystemLanguage current && current == SystemLanguage.Japanese);

        internal static void DrawLanguage()
        {
            int next = EditorGUILayout.Popup("Language", choice, Options);
            if (next == choice) return;
            choice = next;
            EditorPrefs.SetInt(Preference, next);
        }

        internal static string FaceError(string reason)
        {
            if (!Japanese || string.IsNullOrEmpty(reason)) return reason;
            if (reason == "No Avatar Descriptor found.") return "Avatar Descriptor が見つかりません。";
            if (reason.StartsWith("Eyes and mouth")) return "目と口の Mesh が異なります。Face Mesh を手動で選んでください。";
            return "Face Mesh を特定できません。手動で選んでください。";
        }

        internal static string MeshCopyHint => Japanese
            ? "MMD 表情を含む顔 Mesh を別の Asset に保存します。"
            : "Saves a separate face mesh with MMD expressions.";
        internal static string ImportHint => Japanese
            ? "MMDSetup の表情と現在の FX を新規 Preset に保存します。"
            : "Creates a preset from MMDSetup and current FX layers.";

        internal static string PresetStart => Japanese
            ? "Preset を選ぶと表情と FX Layers が読み込まれます。下の項目から手動でも設定できます。"
            : "Choose a preset to load expressions and FX layers, or set them up below.";
        internal static string ReadOnly => Japanese
            ? "この Preset は読み取り専用です。変更を残すには Save As で別名保存してください。"
            : "This preset is read-only. Use Save As to save your edits as a new preset.";
        internal static string EditLocal => Japanese
            ? "変更はこの Avatar に反映されます。Save Preset では FX Layers も保存されます。"
            : "Edits apply to this avatar. Save Preset also saves FX layers.";
        internal static string MuteWdOff => Japanese
            ? "MMD 中のみ、WD Off の State を含む FX Layer を停止します。アクセサリーが初期状態に戻る場合があります。FX Layers で Mute を 1 つ以上指定してください。"
            : "During MMD, mute eligible FX layers with any WD Off state. Accessories may reset temporarily. Select at least one Mute layer in FX Layers.";

        internal static string MergeWarning => Japanese
            ? "追加 FX の WD Off で MMD 表情が止まる場合があります。Match Avatar WD はこの Avatar の MA 設定を変更します。通常時の動作も確認してください。"
            : "WD Off in merged FX can freeze MMD expressions. Match Avatar WD enables matching on this avatar’s MA components. Check accessory behavior outside MMD too.";

        internal static string MergeBaseline => Japanese
            ? "FX の WD On を確認できません。Assigned FX と Replace 設定を確認してください。"
            : "Could not confirm a uniform WD On baseline. Review assigned FX and MA Replace settings first.";

        internal static string WdSkip => Japanese
            ? "すべて On ならコピーは不要です。下の MA Merge Animator も確認してください。"
            : "If assigned states are On, skip copying and check MA Merge Animator below.";
        internal static string FaceHint => Japanese
            ? "表情用の BlendShape を含む Mesh か確認してください。Detect で再検索できます。"
            : "Check that the selected mesh contains the facial expressions. Use Detect to search again.";
        internal static string LayerHint => Japanese
            ? "＋ で追加します。MMD 中に止める場合は Mute、止めたくない場合は Keep を選びます。"
            : "Use + to add a layer. Mute turns it off during MMD. Keep leaves it active.";
        internal static string Automatic => Japanese
            ? "Play Mode に入るときと Avatar のビルド時に自動で適用されます。"
            : "Setup runs automatically in Play Mode and when you build the avatar.";
        internal static string LayerDefault => Japanese
            ? "未指定の Layer は Modular Avatar の設定に従います。"
            : "Unlisted layers follow Modular Avatar settings.";
        internal static string Station => Japanese
            ? "立ったまま使う Station を検出します。MMD 以外の Station でも反応することがあります。"
            : "Non-seated station detection is active. Other stations may also trigger MMD mode.";
        internal static string InvalidPreset => Japanese
            ? "Preset 内の FX 名に空欄や重複があります。修正してください。"
            : "Fix empty or duplicate FX names in the preset.";
        internal static string Unsupported => Japanese
            ? "非対応の Controller は集計から除外されます。Copy Scope を確認してください。"
            : "Unsupported controllers are excluded from the totals. Check the copy scope.";
        internal static string WdWarning => Japanese
            ? "Write Defaults を開いて Controller の警告を確認してください。"
            : "Expand Write Defaults to review controller warnings.";
        internal static string Preserve => Japanese
            ? "現在の設定を維持します。割り当て済みの Controller をすべて変換するには All Assigned を選んでください。"
            : "Keep current settings. Choose All Assigned to convert all assigned controllers.";
        internal static string Copies => Japanese
            ? $"複製は {WriteDefaultsCopies.DefaultFolder} に保存されます。Undo で割り当てを戻しても複製は残ります。"
            : $"Copies are saved in {WriteDefaultsCopies.DefaultFolder}. Undo restores assignments but leaves the files in place.";
        internal static string CopyError => Japanese
            ? "Controller の複製を適用できませんでした。Console を確認してください。"
            : "Could not apply controller copies. See the Console for details.";
        internal static string DetectAtBuild => Japanese
            ? "Face が未指定です。ビルド時に自動検出します。"
            : "No face assigned. Detection will run at build time.";
        internal static string InvalidMesh => Japanese
            ? "Avatar 直下またはその子の有効な Mesh を選んでください。"
            : "Select a valid mesh under the avatar root.";
        internal static string Controller => Japanese
            ? "割り当てた FX Controller を確認してください。"
            : "Check the assigned FX controller.";
        internal static string Duplicate => Japanese
            ? "同じ名前の FX Layer は追加できません。"
            : "Duplicate FX layer names cannot be added.";
        internal static string Import => Japanese
            ? "MMDSetup が 1 つだけ付いた GameObject を選んでください。"
            : "Select an object with exactly one MMDSetup component.";
        internal static string StopPreview => Japanese
            ? "先に他の Preview を停止してください。"
            : "Stop the other animation preview first.";
        internal static string Scene => Japanese
            ? "Scene 上で Face が指定された Avatar を選択してください。"
            : "Select a scene avatar with an assigned face.";
        internal static string Enable => Japanese
            ? "Simple MMD Avatar Setup を有効にして、この Avatar の Face を指定してください。"
            : "Enable setup and assign a face on this avatar.";
        internal static string Busy => Japanese
            ? "別の Preview が実行中です。"
            : "Another preview is active.";
        internal static string Protected => Japanese
            ? "読み取り専用です。Save As で複製してから編集してください。"
            : "Read-only preset. Use Save As to edit a copy.";
        internal static string Template => Japanese
            ? "Preset の変更を反映するには Avatar 側で読み込み直してください。"
            : "Template only. Load it on an avatar to apply changes.";
        internal static string Unique => Japanese
            ? "重複しない Target 名を入力してください。"
            : "Enter a unique target name.";
        internal static string Primary => Japanese
            ? "Source 1 を指定するか、Replace Existing と合成を解除してください。"
            : "Choose a primary source or disable replacement and blending.";
        internal static string NoTarget => Japanese
            ? "対象の表情がありません。Source を選んで生成してください。"
            : "No existing target. Choose a source to generate this expression.";
        internal static string Save => Japanese
            ? "表情と FX Layers を新しい Preset に保存します。"
            : "Save expressions and FX layers to a new preset.";
        internal static string Mesh => Japanese
            ? "Mesh を選ぶと入力を確認できます。名前の直接入力も可能です。"
            : "Select a mesh to check inputs or enter names manually.";
        internal static string Missing => Japanese
            ? "不足している標準 Target： "
            : "Missing standard targets: ";
        internal static string Unchecked => Japanese
            ? "未登録の Target（Mesh 未確認）： "
            : "Not listed (mesh unchecked): ";
        internal static string Empty => Japanese
            ? "一致する設定がありません。"
            : "No matching mappings.";
        internal static string Original => Japanese
            ? "元の Mesh は変更されません。"
            : "The source mesh will be preserved.";
        internal static string Placement => Japanese
            ? "Avatar Descriptor と同じ GameObject またはその直下に配置してください。"
            : "Place the setup on the Avatar Descriptor or a direct child.";
        internal static string Inactive => Japanese
            ? "設定が無効です。Simple MMD Avatar Setup と GameObject を有効にしてください。"
            : "This setup is inactive. Enable the component and its GameObject to include it.";
        internal static string Legacy => Japanese
            ? "旧 MMDSetup が見つかりました。取り込み後に無効にしてください。"
            : "Legacy MMDSetup found. Disable it after importing the mapping.";
        internal static string AutoFace => Japanese
            ? "Face を自動検出しています。Detect で参照を保存してください。"
            : "Using automatic face detection. Click Detect to store the reference.";
        internal static string Face => Japanese
            ? "この Avatar の顔の Mesh を選択してください。"
            : "Select a face mesh under this avatar.";
        internal static string Body => Japanese
            ? "Avatar 直下に Body が複数あります。名前の重複を解消してください。"
            : "Multiple Body objects at the root. Rename duplicates.";
        internal static string Rename => Japanese
            ? "ビルド用の複製で既存の Body の名前が変更されます。"
            : "The existing Body will be renamed on the build copy.";
        internal static string Mapping => Japanese
            ? "顔の Mesh と表情の設定を確認してください。 "
            : "Check the face mesh and mapping. ";
        internal static string Remove => Japanese
            ? "空欄や重複のある FX 設定を − で削除してください。"
            : "Remove empty or duplicate FX overrides with the minus button.";
        internal static string Support => Japanese
            ? "Modular Avatar の設定で MMD World Support を有効にしてください。"
            : "Enable MMD World Support in Modular Avatar settings.";
        internal static string Assign => Japanese
            ? "FX Controller を指定するか、FX の個別設定を削除してください。"
            : "Assign an FX controller or remove the FX overrides.";
    }
}
