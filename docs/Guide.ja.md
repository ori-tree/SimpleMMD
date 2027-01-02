[← SimpleMMD](../README.md) · [English](Guide.md) · [Marycia の表情一覧](Marycia.md)

# SimpleMMD 導入ガイド

## インストール

### [SimpleMMD を VCC に追加する](https://ori-tree.github.io/SimpleMMD/docs/install.html)

1. 上のリンクを開き、未登録の場合は **Modular Avatar** を先に追加します。次に **Add SimpleMMD to VCC** をクリックし、VRChat Creator Companion (VCC) で登録します。
2. **Projects** で対象のプロジェクトを探し、**Manage Project** を開きます。**SimpleMMD** の右にある **+** をクリックし、必要なパッケージも一緒にインストールします。
3. **Open Project** をクリックし、アバターを配置したシーンを開きます。

<details>
<summary>VCC を使わずにインストールする場合</summary>

先に VRChat Avatars SDK、Modular Avatar、NDMF を導入します。[Releases](https://github.com/ori-tree/SimpleMMD/releases/latest) から `.unitypackage` をダウンロードし、Unity の **Assets → Import Package → Custom Package** でファイルを選んで **Import** をクリックします。手順 1 と 3 では **Assets → SimpleMMD** を開いてください。VCC との二重インストールは避けてください。

</details>

## セットアップ

付属の Marycia 用プリセットを使います。他のアバターには個別の設定が必要です。アバターは付属しません。

### 1. SimpleMMD を開く

**Project** で **Packages → SimpleMMD** を開きます。**Packages** は **Assets** の下にあります。

![Assets と Packages](images/packages.png)
![Simple MMD の Prefab](images/list.png)

### 2. Prefab を追加する

**Simple MMD** を **Hierarchy** のアバター（ここでは **bn0010_Marycia**）にドラッグします。アバター1体につき1つだけ追加してください。

![アバター直下の Simple MMD](images/hierarchy.png)

### 3. プリセットを選ぶ

**Hierarchy** で **Simple MMD** を選び、**Project → Packages → SimpleMMD → Presets** の **Marycia**（2P 版は **Marycia 2P**）を **Inspector → Preset** にドラッグします。**Loaded** と表示されればOKです。

![Marycia のプリセット](images/preset.png)
![プリセットを入れる欄](images/empty.png)

### 4. Write Defaults を確認する

**00 Write Defaults** に緑のチェックがあれば手順 5 に進みます。

アニメーションを変更している場合は、コピーの前に[注意点](#write-defaults)をご確認ください。

未改変の Marycia で警告が出たら、**Copy Scope → All Assigned** を選び、**Create and Apply WD On Copies** をクリックします。緑のチェックが付けばOKです。

![Copy Scope とコピー作成ボタン](images/wd.png)

### 5. Face Mesh を設定する

**01 Face Setup** を開き、**Face Mesh** が空なら **Detect** をクリックします。Marycia では **bn0010_Face** が表示されることを確認します。

### 6. 設定を確認して保存する

表情を試したい場合は、**03 MMD Expression Editor** で「びっくり」を検索し、左の三角をクリックして行を開きます。**Preview** をクリックすると、**Scene** で目が大きく開きます。

![びっくりの行を開くと表示される Preview](images/expressions.png)

下にある **Check Setup** をクリックし、**Checks passed** と表示されたら **File → Save** で保存します。

![Marycia の設定完了画面](images/setup.png)

#### 6.1 メニューボタンが不要な場合

**Disable MMD** ボタンを外すには、**Hierarchy** で **Simple MMD** の下にある **Simple MMD Menu** を無効化または削除します。**Tag** を **EditorOnly** に設定してもOKです。変更したらシーンを保存してください。

### 7. 設定完了！

あとはいつもどおりアバターをアップロードしてください。対応ワールドでは自動で MMD モードに切り替わります。

## 困ったときは

- **タブが見つからない** — **Window → General** から必要なタブを開きます。
- **表情が動かない** — **Mute WD Off Layers in MMD** が有効で **Mute** の Layer が 1 つ以上あること、**MA Merge Animator (FX)** に対象外の WD Off Layer が残っていないこと、Modular Avatar の **MMD World Support** が有効なことを確認してください。
- **衣装やアクセサリーが元に戻る** — 衣装の Layer を **Mute** から外してください。WD Off の Layer が MMD 中に初期状態へ戻る場合は、**Keep** に追加するか **Mute WD Off Layers in MMD** をオフにします。FX 全体を無効にする古い設定も確認してください。
- **MMD 以外でジェスチャーが効かない** — **Disable MMD** をオンにしてみてください。立ち姿勢の Station でも MMD と判定される場合があります。

<a name="write-defaults"></a>

<details>
<summary>Write Defaults</summary>

WD Off が必要な場合はコピーを作成せず、元の設定のままにしてください。

**Mute WD Off Layers in MMD** は初期設定で有効です。FX Layer を 1 つ以上 Mute にすると、WD Off の State を含む Layer も MMD 中だけ停止し、終了時に初期 Weight に戻ります。アクセサリーが一時的に初期状態に戻る場合があります。Keep、先頭の Layer、外部から Weight を制御する Layer は対象外です。WD 設定は変更しません。

手動でコピーを作成した場合は、**Edit → Undo** で割り当てを元に戻せます。コピーしたファイルは残ります。

</details>

<details>
<summary>プリセット</summary>

- **Reload Preset** — アバターの設定を選択中のプリセットで上書きします。パッケージを更新するだけでは設定は変わりません。
- **Save Preset** — 編集可能なプリセットに上書き保存します。
- **Save As** — 現在の設定を新しいプリセットとして書き出します。

</details>

<details>
<summary>詳細設定</summary>

- **Mute** — MMD 中はレイヤーの影響を無効にし、終了時にウェイトを 1 に戻します。**Keep** は無効化の対象から外します。未指定のレイヤーは Modular Avatar の設定に従います。
- **Save Face Mesh Copy** — アバターを変更せず、顔のメッシュを別ファイルに保存します。
- **Import MMDSetup** — アバター上の WataOfuton MMDSetup から表情のマッピングを読み込みます。元の顔を指定し、MMDSetup は 1 つだけにしてください。結果を確認したら旧設定を無効にします。

</details>
