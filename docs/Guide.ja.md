[← SimpleMMD](../README.md) · [English](Guide.md) · [Marycia の表情一覧](Marycia.md)

# SimpleMMD 使い方ガイド

## インストール

1. **VRChat Creator Companion (VCC) → Settings → Packages → Add Repository** で、次の URL を 1 件ずつ追加します。登録済みのものは飛ばしてください。
   - Modular Avatar — `https://vpm.nadena.dev/vpm.json`
   - SimpleMMD — `https://ori-tree.github.io/SimpleMMD/index.json`
2. **Projects** でアバターを使うプロジェクトの **Manage Project** を開きます。**SimpleMMD** の **+** をクリックし、必要なパッケージも一緒にインストールします。
3. **Open Project** をクリックし、Unity でアバターを配置したシーンを開きます。

<details>
<summary>VCC を使わずにインストールする場合</summary>

先に VRChat Avatars SDK、Modular Avatar、NDMF を導入します。[Releases](https://github.com/ori-tree/SimpleMMD/releases/latest) から `.unitypackage` をダウンロードし、Unity の **Assets → Import Package → Custom Package** でファイルを選んで **Import** をクリックします。手順 1 と 3 では **Assets → SimpleMMD** を開いてください。VCC との二重インストールは避けてください。

</details>

## セットアップ

ここでは Marycia を例に説明します。アバターは付属しません。

### 1. Packages から SimpleMMD を開く

**Project → Packages → SimpleMMD** を開きます。**Packages** は **Assets** の下にあります。

![Assets と Packages](images/packages.png)
![リスト表示の Simple MMD](images/list.png)

### 2. アバターに Simple MMD を追加する

**Simple MMD** を **Hierarchy** の **bn0010_Marycia** にドラッグします。アバター 1 体につき 1 つだけ追加してください。

![bn0010_Marycia 直下の Simple MMD](images/hierarchy.png)

ボタンが不要な場合は **Simple MMD Menu** を無効にするか、**Tag** を **EditorOnly** に設定するか、この子オブジェクトを削除してください。

### 3. Marycia のプリセットを適用する

**Hierarchy** で **Simple MMD** を選び、**Project → Packages → SimpleMMD → Presets** の **Marycia** を **Inspector → Preset** にドラッグします。

![Marycia のプリセット](images/preset.png)
![空の Preset 欄](images/empty.png)

### 4. Write Defaults を確認する

**00 Write Defaults** に緑のチェックがあれば次に進みます。初期状態の Marycia で **On 0/136** と表示されたら、**Copy Scope → All Assigned** を選び、**Create and Apply WD On Copies** をクリックします。

**Assets → SimpleMMD Generated** に作成されたコピーが割り当てられます。アニメーションを変更している場合は先に[注意点](#write-defaults)をご確認ください。

![All Assigned とコピー作成ボタン](images/wd.png)

### 5. 顔のメッシュを検出する

**01 Face Setup → Face Mesh → Detect** をクリックし、**bn0010_Face** が表示されることを確認します。

### 6. 表情を確認してシーンを保存する

**02 FX Layers in MMD** を下の画像と見比べます。**03 MMD Expression Editor → びっくり → Preview** で **Scene** に表示される表情を確認します。

![びっくりの行](images/expressions.png)

**Check Setup** をクリックし、**Checks passed** と表示されたら **File → Save** で保存します。

![Marycia の設定完了画面](images/setup.png)

タブが見つからない場合は **Window → General** から **Project**、**Hierarchy**、**Inspector**、**Scene** を開けます。

## Write Defaults

**Match Avatar WD on Build** は初期設定で有効です。アバターの FX がすべて WD On の場合、対象のアクセサリーもビルド時に WD On に合わせます。WD Off を前提としたアクセサリーが動かなくなった場合は、この設定または **Simple MMD Avatar Setup** を無効にして再ビルドしてください。

手動でコピーを作成した場合は、**Edit → Undo** で割り当てを元に戻せます。コピーしたファイルは残ります。

## プリセット

- **Reload Preset** — アバターの設定を選択中のプリセットで上書きします。パッケージを更新するだけでは設定は変わりません。
- **Save Preset** — 編集可能なプリセットに上書き保存します。
- **Save As** — 現在の設定を新しいプリセットとして書き出します。

## 詳細設定

- **Mute** — MMD 中はレイヤーの影響を無効にし、終了時にウェイトを 1 に戻します。**Keep** は無効化の対象から外します。未指定のレイヤーは Modular Avatar の設定に従います。
- **Save Face Mesh Copy** — アバターを変更せず、顔のメッシュを別ファイルに保存します。
- **Import MMDSetup** — アバター上の WataOfuton MMDSetup から表情の対応設定を読み込みます。元の顔を指定し、MMDSetup は 1 つだけにしてください。結果を確認したら旧設定を無効にします。

## 困ったときは

- **表情が動かない** — **MA Merge Animator (FX)** に WD Off のアクセサリーがないか、Modular Avatar の **MMD World Support** が有効かを確認してください。
- **衣装が元に戻る** — 衣装のレイヤーを **Mute** から外し、FX 全体を無効にする古い設定が残っていないか確認してください。
- **MMD 以外でジェスチャーが効かない** — 立ったまま使う他の Station でも MMD と判定される場合があります。
